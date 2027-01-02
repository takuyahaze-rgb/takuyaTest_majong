using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Web.Game;

/// <summary>
/// ブラウザでの 1 回の対局。エンジンを動かし、画面が必要とする情報(結果・ログ・点数)をまとめる。
/// 人間は席 0(起家)に座る。
/// </summary>
public sealed class GameSession(AgentFactory factory, ScoreCalculator calculator) : IGameSession
{
    public static readonly string[] DefaultSeatNames = ["あなた", "CPU1", "CPU2", "CPU3"];

    // ───── 対局画面(IGameSession)向け ─────
    public IReadOnlyList<string> SeatNames => DefaultSeatNames;
    public bool HasGame => Engine is not null;
    public int CurrentSeat => Engine?.State.CurrentSeat ?? 0;
    public TurnOptions? Turn => Human?.Turn;
    public CallOptions? Call => Human?.Call;
    public void Submit(TurnAction action) => Human?.Submit(action);
    public void Submit(CallDecision decision) => Human?.Submit(decision);
    // 局の結果を出している間は、局が終わった時点の出来事を見せる(エンジンは次の局の配牌まで先に進み、「東2局 開始」に変わってしまうため)
    IReadOnlyList<string> IGameSession.Log => RoundResult is not null && _endOfRoundLog is not null ? _endOfRoundLog : Log;
    private IReadOnlyList<string>? _endOfRoundLog;
    public DateTime? Deadline => null;   // ひとりで遊ぶときは制限時間なし
    public int TimeLimitSeconds => 0;
    public bool WaitingForOthers => false;
    public int BankMs => 0;
    public int BankSeconds => 0;
    public bool CanUseAiSupport => true;

    private readonly Gate _gate = new();
    private int[] _scores = new int[4];

    // 対局ごとの番号。やめた対局から遅れて届くイベントを無視するために使う
    private int _runId;
    private CancellationTokenSource? _cts;

    /// <summary>状態が変わったときに呼ばれる(画面の再描画用)。</summary>
    public event Action? Changed;

    public GameEngine? Engine { get; private set; }
    public WebHumanAgent? Human { get; private set; }
    public bool IsRunning { get; private set; }
    public int Seed { get; private set; }
    public string? Error { get; private set; }

    /// <summary>CPU が打牌・鳴き(パス以外)をする前の待ち時間(ミリ秒)。</summary>
    public int CpuDelayMs { get; set; } = 1000;

    /// <summary>リーチ中の自動ツモ切りで、ツモ牌を見せておく時間(ミリ秒)。</summary>
    public int AutoDiscardDelayMs { get; set; } = 600;

    /// <summary>「バトルスタート」を出してから、牌・名札・点数などを全部出すまでの時間(ミリ秒)。対戦の BattleTiming.StartEffectMs と同じにする。</summary>
    public const int StartEffectDefaultMs = 1000;

    /// <summary>対局開始の演出(バトルスタート)を出してから配牌するまでの時間(ミリ秒)。</summary>
    public int StartEffectMs { get; set; } = StartEffectDefaultMs;

    /// <summary>表示中の局の結果(「次へ」を押すまで残る)。</summary>
    public RoundResult? RoundResult { get; private set; }
    public IReadOnlyList<int> ScoresBeforeRound { get; private set; } = [];

    public GameResult? FinalResult { get; private set; }

    /// <summary>直近の出来事(リーチ・鳴きなど)。</summary>
    public List<string> Log { get; } = new();

    /// <summary>直近の演出(リーチ・鳴き・和了・流局)。Id が変わるたびに画面が演出を再生する。</summary>
    public EffectInfo? Effect { get; private set; }
    private int _effectId;

    /// <summary>掛け声を鳴らすか。</summary>
    public bool SoundOn { get; set; } = true;

    /// <summary>流局の演出を見せてから結果を出すまでの時間(ミリ秒)。</summary>
    public int ResultDelayMs { get; set; } = 1500;

    /// <summary>
    /// 和了したときに結果を出すまでの時間(ミリ秒)。「ロン」「ツモ」の画像のあと、誰が誰の牌で和了したか(WinBanner)を 3 秒見せる
    /// (勝利演出は 1.1 秒後から 0.5 秒で出てくるので 1.6 秒 + 4 秒。WIN・LOSE の演出も見せる。対戦の BattleTiming.WinResultDelayMs と同じ)。
    /// </summary>
    public int WinResultDelayMs { get; set; } = 5600;

    /// <summary>局の結果を表示してよいか(演出の再生中は false)。</summary>
    public bool IsResultReady { get; private set; }

    /// <summary>人間(席 0)から見た現在の場の状況。</summary>
    /// <remarks>
    /// 局が終わるとエンジンは次の局の配牌まで先に進む(止まるのは次の問い合わせの時点)。
    /// 結果を表示している間は、局が終わった時点の場を見せ続ける。
    /// </remarks>
    public PlayerView? View => Engine is null ? null
        : RoundResult is not null && _endOfRoundView is not null ? _endOfRoundView
        : PlayerView.Create(Engine.State, 0);

    private PlayerView? _endOfRoundView;

    private CpuAgent[] _cpus = [];   // いまの対局の CPU(席 1 から)

    /// <summary>
    /// 対局中に CPU の強さを変える(管理者だけ。<paramref name="levels"/> は CPU1〜CPU3(席 1〜3)の順)。次の問い合わせから新しい強さで打つ。
    /// </summary>
    public void SetCpuLevels(IReadOnlyList<AiLevel> levels)
    {
        for (int i = 0; i < _cpus.Length && i < levels.Count; i++)
            _cpus[i].Inner = factory.Create(levels[i], Seed + i + 1);
    }

    /// <summary>全員同じ強さの CPU で対局を始める。</summary>
    public Task StartAsync(GameLength length, AiLevel cpuLevel, int? seed, int playerCount = 4) =>
        StartAsync(length, [cpuLevel, cpuLevel, cpuLevel], seed, playerCount);

    /// <summary>対局を始める。<paramref name="cpuLevels"/> は CPU1〜CPU3(席 1〜3)の強さ。<paramref name="playerCount"/> が 3 なら 3 人打ち(CPU1・CPU2 だけ)。</summary>
    public async Task StartAsync(GameLength length, IReadOnlyList<AiLevel> cpuLevels, int? seed, int playerCount = 4)
    {
        Seed = seed ?? Random.Shared.Next(1, 1_000_000);
        Error = null;
        RoundResult = null;
        _endOfRoundView = null;
        FinalResult = null;
        Effect = null;
        Log.Clear();
        _gate.Open();
        _cts?.Cancel();
        Human?.Cancel();   // 前の対局が人の入力待ちのままなら打ち切る(残しておくと、前の対局がずっと待ち続ける)
        _cts = new CancellationTokenSource();
        int runId = ++_runId;

        Human = new WebHumanAgent(_gate, () => AutoDiscardDelayMs, _cts.Token);
        Human.Changed += Notify;
        _cpus = Enumerable.Range(1, playerCount - 1)
            .Select(i => new CpuAgent(factory.Create(cpuLevels[i - 1], Seed + i), _gate, () => CpuDelayMs, _cts.Token)).ToArray();
        IPlayerAgent[] agents = [Human, .. _cpus];

        var rules = (playerCount == 3 ? RuleSet.Sanma : RuleSet.Default) with { Length = length };
        Engine = new GameEngine(agents, Seed, rules, calculator);
        Engine.AddObserver(new DelegateObserver(ev => { if (runId == _runId) OnEvent(ev); }), seat: 0);
        IsRunning = true;
        var token = _cts.Token;
        ShowEffect("battle_start", EffectInfo.Center, big: true);
        Notify();

        try
        {
            // 「バトルスタート」を見せてから配牌する
            if (StartEffectMs > 0) await Task.Delay(StartEffectMs, token);
            await Engine.PlayAsync();
        }
        catch (TaskCanceledException)
        {
            // 「やめる」で中断した
        }
        catch (Exception ex)
        {
            if (runId == _runId) Error = ex.ToString();
        }
        if (runId == _runId) IsRunning = false;
        Notify();
    }

    /// <summary>次の局の演出(牌を積み直して「東2局」。<c>RoundIntro</c>)と、そのあと手牌を出すまでの間、対局を止めておく時間(ミリ秒)。</summary>
    public int RoundIntroMs { get; set; } = Components.RoundIntro.HandsHiddenMs;

    /// <summary>局の結果を閉じて、次の局へ進める。次の局の演出を見せてから続ける。</summary>
    public void NextRound()
    {
        RoundResult = null;
        _endOfRoundView = null;
        Notify();
        if (RoundIntroMs <= 0 || FinalResult is not null) _gate.Open();
        else _ = OpenAfterIntroAsync(_runId);
    }

    private async Task OpenAfterIntroAsync(int runId)
    {
        await Task.Delay(RoundIntroMs);
        if (runId == _runId) _gate.Open();   // 「やめる」で終わっていたら何もしない(Quit が開けている)
    }

    /// <summary>対局をやめてタイトルに戻る。</summary>
    public void Quit()
    {
        _runId++;
        _cts?.Cancel();
        Human?.Cancel();
        IsRunning = false;
        Engine = null;
        Human = null;
        RoundResult = null;
        _endOfRoundView = null;
        FinalResult = null;
        Effect = null;
        _gate.Open();
        Notify();
    }

    private void OnEvent(GameEvent e)
    {
        switch (e)
        {
            case GameStarted g:
                _scores = g.Scores.ToArray();
                break;
            case RoundStarted r:
                _scores = r.Scores.ToArray();
                Log.Clear();
                AddLog($"{TileKinds.ToDisplay((int)r.RoundWind)}{r.RoundNumber}局 {r.Honba}本場 開始");
                break;
            case TileDiscarded { Riichi: true } d:
                AddLog($"{SeatNames[d.Seat]} がリーチ");
                ShowEffect("riichi", d.Seat);
                break;
            case RiichiAccepted a:
                _scores[a.Seat] -= 1000;
                break;
            case MeldDeclared m:
                AddLog($"{SeatNames[m.Seat]} が{MeldName(m.Meld.Type)}");
                ShowEffect(m.Meld.Type switch { MeldType.Chi => "chi", MeldType.Pon => "pon", _ => "kan" }, m.Seat);
                break;
            case KitaDeclared k:
                AddLog($"{SeatNames[k.Seat]} が北抜き");
                ShowEffect("kita", k.Seat);
                break;
            case DoraRevealed:
                AddLog("新しいドラ");
                break;
            case RoundEnded end:
                _endOfRoundView = PlayerView.Create(Engine!.State, 0);
                _endOfRoundLog = Log.ToArray();
                ScoresBeforeRound = _scores.ToArray();
                for (int i = 0; i < end.Result.ScoreDeltas.Count; i++) _scores[i] += end.Result.ScoreDeltas[i];
                RoundResult = end.Result;
                _gate.Close();   // 「次へ」を押すまで止める
                ShowRoundEndEffect(end.Result);
                break;
            case GameEnded g:
                FinalResult = g.Result;
                break;
        }
        Notify();
    }

    public static string MeldName(MeldType t) => t switch
    {
        MeldType.Chi => "チー", MeldType.Pon => "ポン", MeldType.Ankan => "暗槓", _ => "カン",
    };

    private void ShowEffect(string name, int seat, bool big = false) =>
        Effect = new EffectInfo(++_effectId, name, seat, big);

    /// <summary>和了・流局の演出を出し、少し待ってから結果を表示できるようにする。</summary>
    private void ShowRoundEndEffect(RoundResult result)
    {
        IsResultReady = false;
        switch (result.Type)
        {
            case RoundEndType.Tsumo:
                ShowEffect("tsumo", result.Wins[0].Winner, big: true);
                break;
            case RoundEndType.Ron:
                ShowEffect("ron", result.Wins[0].Winner, big: true);
                break;
            default:
                ShowEffect("ryukyoku", EffectInfo.Center, big: true);
                break;
        }
        _ = RevealResultAsync(result, _runId);
    }

    private async Task RevealResultAsync(RoundResult result, int runId)
    {
        await Task.Delay(result.Type is RoundEndType.Ron or RoundEndType.Tsumo ? WinResultDelayMs : ResultDelayMs);   // 和了は勝利演出を 4 秒見せる
        if (runId != _runId) return;
        IsResultReady = true;
        Notify();
    }

    private void AddLog(string message)
    {
        Log.Add(message);
        if (Log.Count > 4) Log.RemoveAt(0);
    }

    private void Notify() => Changed?.Invoke();
}

/// <summary>
/// 演出 1 回分。<paramref name="Name"/> は画像・音声のファイル名(riichi, chi, pon, kan, ron, tsumo, ryukyoku)。
/// <paramref name="Seat"/> は演出を出す席(<see cref="Center"/> なら卓の中央)。<paramref name="IsBig"/> は和了・流局の大きな演出。
/// </summary>
public sealed record EffectInfo(int Id, string Name, int Seat, bool IsBig)
{
    public const int Center = -1;

    /// <summary>演出を出した時刻(画面を作り直したときに、前に出した演出をもう一度出さないため)。</summary>
    public DateTime ShownAt { get; init; } = DateTime.UtcNow;

    /// <summary>この時間より前に出した演出は、画面を作り直しても出さない(ミリ秒。鳴き・和了の演出より少し長く)。</summary>
    public const int FreshMs = 3000;

    /// <summary>出したばかりの演出か。</summary>
    public bool IsFresh(DateTime now) => (now - ShownAt).TotalMilliseconds < FreshMs;
}
