using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Online;

/// <summary>部屋の人に、部屋の様子・対局の画面を送る(サーバーでは SignalR で送る。テストでは記録する)。</summary>
public interface IBattleSender
{
    void SendRoom(string playerId, RoomState room);
    void SendSnapshot(string playerId, BattleSnapshot snapshot);
}

/// <summary>待ち時間(テストでは 0 にして速く回す)。</summary>
public sealed class BattleTiming
{
    /// <summary>CPU が打牌・鳴き(パス以外)をする前の待ち時間。</summary>
    public int CpuDelayMs { get; init; } = 1000;

    /// <summary>リーチ中の自動ツモ切りで、ツモ牌を見せておく時間。</summary>
    public int AutoDiscardDelayMs { get; init; } = 600;

    /// <summary>「バトルスタート」を出してから配牌するまでの時間(Mahjong.Web の GameSession.StartEffectDefaultMs と同じ)。</summary>
    public int StartEffectMs { get; init; } = 1000;

    /// <summary>流局の演出を見せてから結果を出すまでの時間。</summary>
    public int ResultDelayMs { get; init; } = 1500;

    /// <summary>
    /// 和了したときに結果を出すまでの時間。「ロン」「ツモ」の画像のあと、誰が誰の牌で和了したか(WinBanner)を 4 秒見せる(WIN・LOSE の演出も出す)
    /// (勝利演出は 1.1 秒後から 0.5 秒で出てくるので 1.6 秒 + 4 秒)。
    /// </summary>
    public int WinResultDelayMs { get; init; } = 5600;

    /// <summary>
    /// 次の局へ進むときに、ブラウザが局の演出(牌を積み直して「東2局」1.8 秒と、そのあと手牌を出すまでの 1 秒。RoundIntro.HandsHiddenMs と同じ)の間、対局を止めておく時間。
    /// その間は手牌を出さないので、手番の制限時間が減らないよう止めておく。
    /// </summary>
    public int RoundIntroMs { get; init; } = 2800;

    /// <summary>スタンプを出しておく時間(Mahjong.Web の Stamps.ShowMs と同じ)。</summary>
    public int StampShowMs { get; init; } = 3000;

    /// <summary>同じ人が続けてスタンプを出せるまでの間(Mahjong.Web の Stamps.CooldownMs と同じ。連打で画面を埋めないようにする)。</summary>
    public int StampCooldownMs { get; init; } = 4000;

    /// <summary>その局の結果を出すまでの時間(和了は勝利演出のぶん長く待つ)。</summary>
    public int ResultDelayOf(RoundResult result) =>
        result.Type is RoundEndType.Ron or RoundEndType.Tsumo ? WinResultDelayMs : ResultDelayMs;

    /// <summary>局の結果で、全員が「次へ」を押すのを待つ最長の時間。過ぎたら次の局へ進む。</summary>
    public int ReadyTimeoutMs { get; init; } = 90_000;

    /// <summary>制限時間に足す猶予(通信の遅れの分)。</summary>
    public int TimeLimitGraceMs { get; init; } = 500;

    /// <summary>テスト用: 制限時間をミリ秒で上書きする(null なら設定の秒数を使う)。</summary>
    public int? TimeLimitMsOverride { get; init; }

    /// <summary>制限時間(ミリ秒。0 なら制限なし)。</summary>
    public int TimeLimitMs(BattleSettings settings) => TimeLimitMsOverride ?? settings.TimeLimitSeconds * 1000;

    /// <summary>テスト用: 持ち時間をミリ秒で上書きする(null なら設定の秒数を使う)。</summary>
    public int? BankMsOverride { get; init; }

    /// <summary>持ち時間(ミリ秒)。制限時間なしのときは使わない。</summary>
    public int BankMs(BattleSettings settings) => TimeLimitMs(settings) <= 0 ? 0 : BankMsOverride ?? settings.BankSeconds * 1000;
}

/// <summary>部屋にいる人 1 人。</summary>
public sealed class BattleMember(string playerId, string name, int seat)
{
    public string PlayerId { get; } = playerId;
    public string Name { get; set; } = name;
    /// <summary>席(3 人打ちに変えたとき、席 3 の人は空いている席へ移る)。</summary>
    public int Seat { get; set; } = seat;
    public bool IsHost { get; set; }
    public bool IsConnected { get; set; } = true;

    /// <summary>対局中に部屋を出た(対局が終わったら席を空ける)。</summary>
    public bool HasLeft { get; set; }

    /// <summary>局の結果で「次へ」を押した。</summary>
    public bool IsReady { get; set; }

    /// <summary>持ち時間の残り(ミリ秒)。</summary>
    public int BankMs { get; set; }

    /// <summary>AI サポートを使うか。</summary>
    public bool AiSupport { get; set; }

    /// <summary>管理者が「みんなにも」「自分のみ」を選んだ声と、ほかの人が使えるもの(管理者でなければ、選んでいなければ null)。</summary>
    public SeatStyle? Style { get; set; }

    /// <summary>選んだアイコンの ID(選んでいなければ null)。</summary>
    public string? Icon { get; set; }

    /// <summary>最後に出したスタンプと、出した時刻(Environment.TickCount64)。</summary>
    public SeatStamp? Stamp { get; set; }
    public long StampAt { get; set; }

    internal RemotePlayerAgent? Agent { get; set; }

    /// <summary>特別なオート(AI が代わりに打つ)の設定。null なら自分で打つ。</summary>
    public ForcedAuto? Forced { get; set; }

    /// <summary>特別なオートにした管理者(その人が部屋を抜けたら、解除できないオートも本人が解除できるようにする)。</summary>
    public string? ForcedBy { get; set; }

    /// <summary>続けて時間切れでツモ切りになった回数(自分で操作したら 0 に戻す)。</summary>
    public int TimeoutTurns { get; set; }
}

/// <summary>
/// 対戦の部屋 1 つ。最大 4 人(3 人打ちは 3 人)が入り、部屋を作った人が設定を決めて対局を始める。空いた席は CPU が打つ。
/// 対局はサーバー上のエンジンで進め、状態が変わるたびに、人ごとに席を回した画面(BattleSnapshot)を送る。
/// </summary>
public sealed class BattleRoom
{
    public const int MaxNameLength = 12;

    /// <summary>スコアシートに残す対局の数(これより多くなったら古いものから消す)。</summary>
    public const int MaxScoreBook = 100;

    /// <summary>この部屋で終わった対局の記録(古い順)。</summary>
    public IReadOnlyList<ScoreBookEntry> ScoreBook { get { lock (_lock) return _scoreBook.ToArray(); } }

    private readonly object _lock = new();
    private readonly List<BattleMember> _members = new();
    private readonly IBattleSender _sender;
    private readonly AgentFactory _factory;
    private readonly ScoreCalculator? _calculator;

    // 対局中の状態(エンジンのスレッドで更新し、送るときに読む)
    private GameEngine? _engine;
    private CancellationTokenSource _cts = new();
    private PlayerView?[] _views = new PlayerView?[4];
    private PlayerView?[] _endOfRoundViews = new PlayerView?[4];
    private string[] _seatNames = ["", "", "", ""];
    private string[] _seatKeys = ["", "", "", ""];   // 席ごとの、スコアシートで人を見分ける印(ScoreBookEntry.Keys)
    private readonly Dictionary<string, int> _playerNumbers = new();   // 部屋に入った人の番号(入った順。抜けて入り直しても同じ)
    private int[] _scores = new int[4];
    private int[] _scoresBeforeRound = new int[4];
    private RoundResult? _roundResult;
    private bool _resultReady;
    private GameResult? _finalResult;
    private DateTime? _gameStartedUtc;   // いまの対局を始めた時刻(スコアシートに書く)
    private readonly List<ScoreBookEntry> _scoreBook = new();   // この部屋で終わった対局の記録(スコアシート。部屋があるあいだ残す)
    private int _manualCount;          // _scoreBook の前にある、部屋主が手で入れた行の数
    private string? _scoreBookLabel;   // 部屋主が手で入れた「部屋番号：」
    private BattleEffect? _effect;
    private int _effectId;
    private int _stampSerial;
    private readonly List<string> _log = new();
    private string[]? _endOfRoundLog;   // 局が終わった時点の出来事(結果を出している間に見せる)
    private int _seed;
    private readonly Dictionary<int, RoomCpuAgent> _cpuAgents = new();   // いまの対局の CPU(席ごと。管理者が強さを変えたら AI を入れ替える)
    private int? _hostSeed;   // 部屋主が対局を始めたときに送ったシード(管理者が URL で決めたもの。null はランダム)
    private string? _error;

    public BattleRoom(string code, IBattleSender sender, AgentFactory factory, ScoreCalculator? calculator = null, BattleTiming? timing = null)
    {
        Code = code;
        _sender = sender;
        _factory = factory;
        _calculator = calculator;
        Timing = timing ?? new BattleTiming();
    }

    public string Code { get; }
    public BattleTiming Timing { get; }
    public BattleSettings Settings { get; private set; } = new();
    public bool IsPlaying { get; private set; }

    /// <summary>最後に誰かが操作した時刻(使われなくなった部屋を片付けるのに使う)。</summary>
    public DateTime LastActivityUtc { get; private set; } = DateTime.UtcNow;

    /// <summary>接続している人がいない(片付けてよい)。</summary>
    public bool IsEmpty { get { lock (_lock) return _members.All(m => !m.IsConnected || m.HasLeft); } }

    internal RoomGate Gate { get; } = new();
    internal CancellationToken Token => _cts.Token;

    // ───── 部屋の操作 ─────

    /// <summary>部屋に入る。同じ ID の人がいれば、つなぎ直し(対局中でも戻れる)。</summary>
    public JoinResult Join(string playerId, string name, bool asHost = false)
    {
        lock (_lock)
        {
            Touch();
            name = UniqueNameLocked(CleanName(name), playerId);
            var existing = _members.FirstOrDefault(m => m.PlayerId == playerId);
            if (existing is not null)
            {
                existing.IsConnected = true;
                existing.HasLeft = false;
                existing.Name = name;
            }
            else
            {
                if (IsPlaying) return new JoinResult(null, "対局中のため入れません。対局が終わるまでお待ちください。");
                // 前の対局の途中で部屋を出た人の席は空いている(待機画面でも空席として見せている)
                _members.RemoveAll(m => m.HasLeft);
                var free = Enumerable.Range(0, Settings.PlayerCount).Where(s => _members.All(m => m.Seat != s)).ToList();
                if (free.Count == 0) return new JoinResult(null, $"満席です(最大{Settings.PlayerCount}人)。");
                existing = new BattleMember(playerId, name, free[0]) { IsHost = asHost || _members.Count == 0 };
                _members.Add(existing);
            }
        }
        BroadcastRoom();
        Broadcast();
        return new JoinResult(StateFor(playerId), null);
    }

    /// <summary>部屋を出る。対局中なら CPU が代わりに打ち、対局が終わったら席を空ける。</summary>
    public void Leave(string playerId)
    {
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null) return;
            if (IsPlaying)
            {
                m.HasLeft = true;
                m.IsConnected = false;
                m.Agent?.TakeOverByCpu();
            }
            else
            {
                _members.Remove(m);
            }
            FreeForcedByLocked(playerId);
            ResumeIfPausedByLocked(playerId);
            PassHostIfNeeded();
        }
        BroadcastRoom();
        Broadcast();
        OpenGateIfAllReady();
    }

    /// <summary>接続が切れた。対局中は CPU が代わりに打ち、つなぎ直せば戻れる。待機中なら部屋を出たことにする。</summary>
    public void Disconnect(string playerId)
    {
        bool playing;
        lock (_lock) playing = IsPlaying;
        if (!playing) { Leave(playerId); return; }
        lock (_lock)
        {
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null) return;
            if (!IsPlaying) _members.Remove(m);   // 確かめている間に対局が終わった: 待機中の切断と同じく部屋を出たことにする
            m.IsConnected = false;
            m.Agent?.TakeOverByCpu();
            FreeForcedByLocked(playerId);
            ResumeIfPausedByLocked(playerId);
            PassHostIfNeeded();
        }
        BroadcastRoom();
        Broadcast();
        OpenGateIfAllReady();
    }

    /// <summary>
    /// 部屋主が手で入れたスコアシート(<see cref="ManualScoreBook"/>)を預ける。前に手で入れた行と入れ替え、この部屋で対局した行はその後ろに残す。
    /// 部屋主だけ、対局していないときだけ。中身がおかしい(人数が 3・4 人でない、名前が空・長すぎる、点が大きすぎる、行が多すぎる)ときは断る。
    /// </summary>
    public bool SetManualScoreBook(string playerId, ManualScoreBook book)
    {
        if (book?.Entries is null || book.Entries.Count > ManualScoreBook.MaxRows) return false;
        var rows = new List<ScoreBookEntry>();
        foreach (var e in book.Entries)
        {
            if (e?.Names is null || e.FinalScores is null || e.Names.Count is not (3 or 4) || e.FinalScores.Count != e.Names.Count) return false;
            var names = e.Names.Select(n => (n ?? "").Trim()).ToArray();
            if (names.Any(n => n.Length is 0 or > ManualScoreBook.MaxNameLength)) return false;
            if (e.StartingPoints is <= 0 or > 1_000_000 || e.FinalScores.Any(s => Math.Abs((long)s - e.StartingPoints) > 10_000_000)) return false;
            rows.Add(new ScoreBookEntry(names, e.FinalScores.ToArray(), e.StartingPoints, 0)
            {
                IsManual = true,
                StartedUtc = e.StartedUtc is DateTime s ? DateTime.SpecifyKind(s, DateTimeKind.Utc) : null,
                EndedUtc = e.EndedUtc is DateTime t ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : null,
            });
        }
        string? label = string.IsNullOrWhiteSpace(book.Label) ? null : book.Label.Trim();
        if (label is { Length: > ManualScoreBook.MaxLabelLength }) return false;
        lock (_lock)
        {
            Touch();
            if (IsPlaying || !IsHostLocked(playerId)) return false;
            _scoreBook.RemoveRange(0, _manualCount);
            _scoreBook.InsertRange(0, rows);
            _manualCount = rows.Count;
            _scoreBookLabel = label;
            while (_scoreBook.Count > MaxScoreBook) RemoveOldestScoreLocked();
        }
        BroadcastRoom();
        return true;
    }

    /// <summary>スコアシートのいちばん古い行を消す(手で入れた行なら、その数も減らす)。</summary>
    private void RemoveOldestScoreLocked()
    {
        _scoreBook.RemoveAt(0);
        if (_manualCount > 0) _manualCount--;
    }

    /// <summary>設定を変える(部屋を作った人だけ。対局中は変えられない)。</summary>
    public bool UpdateSettings(string playerId, BattleSettings settings)
    {
        lock (_lock)
        {
            Touch();
            if (IsPlaying || !IsHostLocked(playerId)) return false;
            var next = settings.Normalize();
            if (next.PlayerCount == 3)
            {
                // 3 人打ちにするときは、席 3 の人を空いている席へ移す(4 人そろっていたら 3 人打ちにはできない)
                var present = _members.Where(m => !m.HasLeft).ToList();
                if (present.Count > 3) return false;
                foreach (var m in present.Where(m => m.Seat >= 3))
                    m.Seat = Enumerable.Range(0, 3).First(s => present.All(x => x.Seat != s));
            }
            Settings = next;
        }
        BroadcastRoom();
        return true;
    }

    /// <summary>
    /// 対局を始める(部屋主だけ。終局のあとの「続けて対局する」は、部屋にいる誰でも)。空いた席は CPU が打つ。
    /// </summary>
    public bool Start(string playerId, int? seed = null)
    {
        lock (_lock)
        {
            Touch();
            if (IsPlaying || !(IsHostLocked(playerId) || CanContinueLocked(playerId))) return false;
            // 前の対局で部屋を出た人の席を空ける
            _members.RemoveAll(m => m.HasLeft || !m.IsConnected);
            // 3 人打ちで席 3 にいる人(設定を変えたあとに戻ってきた人)は、空いている席へ移す。席が足りなければ始めない
            if (_members.Count > Settings.PlayerCount) return false;
            foreach (var m in _members.Where(m => m.Seat >= Settings.PlayerCount).ToList())
                m.Seat = Enumerable.Range(0, Settings.PlayerCount).First(s => _members.All(x => x.Seat != s));
            IsPlaying = true;
            _cts = new CancellationTokenSource();
            ResumeLocked();   // 前の対局で止めたままなら戻す
            lock (_pauseLock) _pausedTotalMs = 0;
            // シードは部屋主の URL のもの。部屋主でない人の「続けて対局する」では、部屋主が最後に始めたときのシード(決めていなければランダム)を使う
            if (IsHostLocked(playerId)) _hostSeed = seed;
            _seed = _hostSeed ?? Random.Shared.Next(1, 1_000_000);
            _views = new PlayerView?[4];
            _endOfRoundViews = new PlayerView?[4];
            _roundResult = null;
            _resultReady = false;
            _finalResult = null;
            _error = null;
            _log.Clear();
            int n = Settings.PlayerCount;
            _seatNames = new string[n];
            _seatKeys = new string[n];
            _scores = new int[n];
            _scoresBeforeRound = new int[n];
            int cpuNumber = 0;
            var agents = new IPlayerAgent[n];
            _cpuAgents.Clear();
            for (int seat = 0; seat < n; seat++)
            {
                var member = _members.FirstOrDefault(m => m.Seat == seat);
                if (member is not null)
                {
                    member.IsReady = false;
                    member.BankMs = Timing.BankMs(Settings);
                    member.TimeoutTurns = 0;
                    if (member.Forced is { ByTimeout: true }) member.Forced = null;   // 時間切れで切り替えた分は、次の対局では戻す(管理者が決めたものはそのまま)
                    member.Agent = new RemotePlayerAgent(this, member, _factory.Create(AiLevel.Efficiency), level => _factory.Create(level));
                    agents[seat] = member.Agent;
                    _seatNames[seat] = member.Name;
                    if (!_playerNumbers.TryGetValue(member.PlayerId, out int number)) _playerNumbers[member.PlayerId] = number = _playerNumbers.Count + 1;
                    _seatKeys[seat] = $"p{number}";
                }
                else
                {
                    var cpu = new RoomCpuAgent(_factory.Create(Settings.CpuLevelOf(seat), _seed + seat), this);
                    _cpuAgents[seat] = cpu;
                    agents[seat] = cpu;
                    string cpuName;
                    do cpuName = $"CPU{++cpuNumber}";
                    while (_members.Any(m => m.Name == cpuName));   // 「CPU1」という名前の人がいても見分けられるように
                    _seatNames[seat] = cpuName;
                    _seatKeys[seat] = "cpu:" + cpuName;
                }
            }
            _engine = new GameEngine(agents, _seed, Settings.CreateRules(), _calculator);
            _engine.AddObserver(new RoomObserver(this));
            ShowEffect("battle_start", -1, big: true);
        }
        BroadcastRoom();
        Broadcast();
        _ = RunAsync(_engine, _cts.Token);
        return true;
    }

    public void SubmitTurn(string playerId, TurnAction action)
    {
        Touch();
        if (AgentOf(playerId)?.Submit(action) != true) Resend(playerId);
    }

    public void SubmitCall(string playerId, CallDecision decision)
    {
        Touch();
        if (AgentOf(playerId)?.Submit(decision) != true) Resend(playerId);
    }

    /// <summary>
    /// 受け付けなかった操作を送ってきた人に、今の画面を送り直す。ブラウザは操作を送ると次の画面が届くまでボタンを消すので、
    /// 送り直さないと(時間切れの直後に押した・できない操作だったときなど)制限時間なしの対局で先へ進めなくなる。
    /// </summary>
    private void Resend(string playerId)
    {
        if (SnapshotFor(playerId) is { } snapshot) _sender.SendSnapshot(playerId, snapshot);
    }

    /// <summary>AI サポートを使うかを決める(人ごと。対局中でも変えられる)。</summary>
    public void SetAiSupport(string playerId, bool on)
    {
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null) return;
            m.AiSupport = on;
        }
        BroadcastRoom();
        Broadcast();
    }

    /// <summary>
    /// 席の見た目と声を決める(管理者だけ。合言葉はハブで確かめてから呼ぶ)。null で取り消す。対局中でも変えられ、全員の画面に送る。
    /// </summary>
    /// <summary>
    /// CPU の強さを変える(管理者だけ。合言葉はハブで確かめてから呼ぶ。<paramref name="levels"/> は席 0〜3 の順)。
    /// 対局中でも変えられ、いまの対局の CPU は次の問い合わせから新しい強さで打つ。待機画面の設定にも入る。
    /// </summary>
    public void SetCpuLevels(IReadOnlyList<AiLevel> levels)
    {
        lock (_lock)
        {
            Touch();
            var next = (Settings with { CpuLevels = Enumerable.Range(0, 4).Select(s => s < levels.Count ? levels[s] : Settings.CpuLevelOf(s)).ToArray() }).Normalize();
            Settings = next;
            if (IsPlaying)
                foreach (var (seat, cpu) in _cpuAgents)
                    cpu.Inner = _factory.Create(next.CpuLevelOf(seat), _seed + seat);
        }
        BroadcastRoom();
        Broadcast();
    }

    /// <summary>
    /// 特別なオートにする・やめる(管理者だけ。合言葉はハブで確かめてから呼ぶ)。<paramref name="seat"/> は部屋の席の番号。
    /// null でやめる。入力待ちのところなら、すぐ AI が代わりに打つ。返り値はその席に人がいたか。
    /// </summary>
    public bool SetForcedAuto(int seat, ForcedAuto? forced, string? byPlayerId = null)
    {
        RemotePlayerAgent? agent;
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.Seat == seat && !x.HasLeft);
            if (m is null) return false;
            m.Forced = forced is null ? null : forced.Normalize() with { ByTimeout = false };
            m.ForcedBy = m.Forced is null ? null : byPlayerId;
            m.TimeoutTurns = 0;
            agent = m.Forced is not null ? m.Agent : null;
        }
        agent?.TakeOverByForced();
        BroadcastRoom();
        Broadcast();
        OpenGateIfAllReady();
        return true;
    }

    // ───── 一時停止(管理者だけ) ─────

    private readonly object _pauseLock = new();   // 一時停止の状態(_lock の中からも読むので、こちらからは _lock を取らない)
    private bool _paused;
    private DateTime _pausedAt;
    private long _pausedTotalMs;   // この対局で止まっていた時間の合計(いま止まっている分は含まない)
    private TaskCompletionSource? _resumed;   // 止まっている間だけある(再開したら終わる)
    private string? _pausedBy;   // 止めた管理者(その人が部屋を抜けたら再開する)

    /// <summary>対局を一時停止しているか。</summary>
    public bool IsPaused { get { lock (_pauseLock) return _paused; } }

    /// <summary>この対局で止まっていた時間の合計(いま止まっていれば、その分も含める)。制限時間・待ち時間から除くのに使う。</summary>
    internal long PausedTotalMs()
    {
        lock (_pauseLock) return _pausedTotalMs + (_paused ? (long)(DateTime.UtcNow - _pausedAt).TotalMilliseconds : 0);
    }

    /// <summary>止まっていれば、再開するまで待つ(止まっていなければすぐ終わる)。</summary>
    internal Task WaitResumedAsync()
    {
        Task? t;
        lock (_pauseLock) t = _resumed?.Task;
        return t is null ? Task.CompletedTask : t.WaitAsync(Token);
    }

    /// <summary>止まっている時間を数えずに、<paramref name="ms"/> ミリ秒待つ(CPU の間・結果を出すまでの時間など)。</summary>
    internal async Task DelayAsync(int ms)
    {
        var started = DateTime.UtcNow;
        long p0 = PausedTotalMs();
        while (true)
        {
            await WaitResumedAsync();
            long left = ms - ((long)(DateTime.UtcNow - started).TotalMilliseconds - (PausedTotalMs() - p0));
            if (left <= 0) return;
            await Task.Delay((int)left, Token);
        }
    }

    /// <summary>
    /// 対局を一時停止する(管理者だけ。合言葉はハブで確かめてから呼ぶ)。止まっている間は誰も打てず(CPU・オートも打たない)、制限時間も進まない。
    /// 返り値は止めたか(対局中でなければ止めない)。
    /// </summary>
    public bool Pause(string byPlayerId)
    {
        lock (_lock)
        {
            Touch();
            if (!IsPlaying || _finalResult is not null) return false;
            lock (_pauseLock)
            {
                _pausedBy = byPlayerId;
                if (!_paused)
                {
                    _paused = true;
                    _pausedAt = DateTime.UtcNow;
                    _resumed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                }
            }
        }
        BroadcastRoom();
        Broadcast();
        return true;
    }

    /// <summary>一時停止を解除する(管理者だけ。合言葉はハブで確かめてから呼ぶ)。返り値は止まっていたか。</summary>
    public bool Resume()
    {
        bool was;
        lock (_lock)
        {
            Touch();
            was = ResumeLocked();
        }
        if (!was) return false;
        BroadcastRoom();
        Broadcast();
        OpenGateIfAllReady();   // 止まっている間に全員が「次へ」を押していたら進む
        return true;
    }

    /// <summary>止まっていれば再開する。返り値は止まっていたか。</summary>
    private bool ResumeLocked()
    {
        TaskCompletionSource? tcs;
        lock (_pauseLock)
        {
            if (!_paused) return false;
            _paused = false;
            _pausedTotalMs += (long)(DateTime.UtcNow - _pausedAt).TotalMilliseconds;
            _pausedBy = null;
            tcs = _resumed;
            _resumed = null;
        }
        tcs?.TrySetResult();
        return true;
    }

    /// <summary>止めた管理者が部屋を抜けた・切断したら再開する(解除する人がいなくなって、ずっと止まったままにならないように)。</summary>
    private void ResumeIfPausedByLocked(string playerId)
    {
        bool by;
        lock (_pauseLock) by = _paused && _pausedBy == playerId;
        if (by) ResumeLocked();
    }

    /// <summary>その人が自分で特別なオートを解除する(解除できる設定のときだけ)。返り値は解除したか。</summary>
    public bool ReleaseForcedAuto(string playerId)
    {
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m?.Forced is not { CanRelease: true }) return false;
            m.Forced = null;
            m.ForcedBy = null;
            m.TimeoutTurns = 0;
        }
        BroadcastRoom();
        Broadcast();
        return true;
    }

    /// <summary>
    /// 管理者が部屋を抜けた・切断したら、その人が「解除できない」でオートにした人も、自分で解除できるようにする(解除する人がいなくなって、ずっとオートのままにならないように)。
    /// </summary>
    private void FreeForcedByLocked(string playerId)
    {
        foreach (var x in _members.Where(x => x.ForcedBy == playerId && x.Forced is { CanRelease: false }))
            x.Forced = x.Forced! with { CanRelease = true };
    }

    /// <summary>時間切れのツモ切りが続いたので、CPU に切り替える(その人は「自分で打つ」で戻れる)。</summary>
    internal void ForceAutoByTimeout(BattleMember member)
    {
        lock (_lock)
        {
            if (member.Forced is not null || member.HasLeft) return;
            member.Forced = new ForcedAuto(ForcedAuto.TimeoutLevel, CanRelease: true, ByTimeout: true);
        }
        BroadcastRoom();
        Broadcast();
        OpenGateIfAllReady();
    }

    public void SetStyle(string playerId, SeatStyle? style)
    {
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null) return;
            m.Style = style?.Normalize();
        }
        Broadcast();
    }

    /// <summary>
    /// 自分の席の近くに出すアイコンを選ぶ(誰でも。null で外す)。使える ID はブラウザが URL の設定と管理者の設定で決め、
    /// サーバーは管理者が選べるアイコンを決めているときだけ、それ以外を全員の画面に出さない(<see cref="SeatIconsLocked"/>)。
    /// </summary>
    public void SetIcon(string playerId, string? iconId)
    {
        if (iconId is not null && !SeatStamp.IsValidId(iconId)) return;
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null || m.Icon == iconId) return;
            m.Icon = iconId;
        }
        Broadcast();
    }

    /// <summary>
    /// 対局中にスタンプを出す(全員の画面の、その人の席の近くに出る)。前に出してから <see cref="BattleTiming.StampCooldownMs"/> 経っていなければ断る。
    /// 返り値は出せたか。
    /// </summary>
    public bool SendStamp(string playerId, string? stampId)
    {
        if (!SeatStamp.IsValidId(stampId)) return false;
        lock (_lock)
        {
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null || m.HasLeft || _engine is null) return false;
            long now = Environment.TickCount64;
            if (m.Stamp is not null && now - m.StampAt < Timing.StampCooldownMs) return false;
            Touch();
            m.Stamp = new SeatStamp(stampId!, ++_stampSerial);
            m.StampAt = now;
        }
        Broadcast();
        return true;
    }

    /// <summary>局の結果で「次へ」を押した。全員が押したら次の局へ進む。</summary>
    public void Ready(string playerId)
    {
        lock (_lock)
        {
            Touch();
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            if (m is null || _roundResult is null) return;
            m.IsReady = true;
        }
        Broadcast();
        OpenGateIfAllReady();
    }

    /// <summary>部屋を閉じる(対局を止める)。</summary>
    public void Close()
    {
        _cts.Cancel();
        lock (_lock) foreach (var m in _members) m.Agent?.Cancel();
        Gate.Open();
    }

    /// <summary>その人に送る部屋の様子。</summary>
    public RoomState? StateFor(string playerId)
    {
        lock (_lock)
        {
            var me = _members.FirstOrDefault(m => m.PlayerId == playerId);
            if (me is null) return null;
            var seats = Enumerable.Range(0, Settings.PlayerCount).Select(s =>
            {
                var m = _members.FirstOrDefault(x => x.Seat == s && !x.HasLeft);
                return new SeatInfo(s, m?.Name, m?.IsHost ?? false, m?.IsConnected ?? false, m?.AiSupport ?? false, m?.Forced);
            }).ToArray();
            return new RoomState(Code, seats, Settings, me.Seat, IsPlaying)
            {
                Version = ++_snapshotVersion,
                ManualScoreBook = _scoreBook.Take(_manualCount).ToArray(),
                ScoreBookLabel = _scoreBookLabel,
            };
        }
    }

    // ───── 対局の進行 ─────

    private async Task RunAsync(GameEngine engine, CancellationToken token)
    {
        try
        {
            if (Timing.StartEffectMs > 0) await DelayAsync(Timing.StartEffectMs);
            await engine.PlayAsync();
        }
        catch (OperationCanceledException)
        {
            // 部屋を閉じた
        }
        catch (Exception ex)
        {
            lock (_lock) _error = ex.Message;
        }
        lock (_lock)
        {
            IsPlaying = false;
            ResumeLocked();
            foreach (var m in _members) m.Agent = null;
            _members.RemoveAll(m => m.HasLeft);   // 対局中に部屋を出た人の席を空ける
            PassHostIfNeeded();
        }
        BroadcastRoom();
        Broadcast();
    }

    private sealed class RoomObserver(BattleRoom room) : IGameObserver
    {
        public void OnEvent(GameEvent e) => room.OnEvent(e);
    }

    private void OnEvent(GameEvent e)
    {
        lock (_lock)
        {
            switch (e)
            {
                case GameStarted g:
                    _scores = g.Scores.ToArray();
                    _gameStartedUtc = DateTime.UtcNow;   // スコアシートの日付の「〇:〇〇～」
                    break;
                case RoundStarted r:
                    _scores = r.Scores.ToArray();
                    _log.Clear();
                    AddLog($"{TileKinds.ToDisplay((int)r.RoundWind)}{r.RoundNumber}局 {r.Honba}本場 開始");
                    break;
                case TileDiscarded { Riichi: true } d:
                    AddLog($"{_seatNames[d.Seat]} がリーチ");
                    ShowEffect("riichi", d.Seat);
                    break;
                case RiichiAccepted a:
                    _scores[a.Seat] -= 1000;
                    break;
                case MeldDeclared m:
                    AddLog($"{_seatNames[m.Seat]} が{MeldName(m.Meld.Type)}");
                    ShowEffect(m.Meld.Type switch { MeldType.Chi => "chi", MeldType.Pon => "pon", _ => "kan" }, m.Seat);
                    break;
                case KitaDeclared k:
                    AddLog($"{_seatNames[k.Seat]} が北抜き");
                    ShowEffect("kita", k.Seat);
                    break;
                case DoraRevealed:
                    AddLog("新しいドラ");
                    break;
                case RoundEnded end:
                    for (int s = 0; s < _engine!.State.PlayerCount; s++) _endOfRoundViews[s] = PlayerView.Create(_engine.State, s);
                    _endOfRoundLog = _log.ToArray();
                    _scoresBeforeRound = _scores.ToArray();
                    for (int i = 0; i < end.Result.ScoreDeltas.Count; i++) _scores[i] += end.Result.ScoreDeltas[i];
                    _roundResult = end.Result;
                    _resultReady = false;
                    foreach (var m in _members) m.IsReady = false;
                    Gate.Close();   // 全員が「次へ」を押すまで止める
                    var r0 = end.Result;
                    if (r0.Type == RoundEndType.Tsumo) ShowEffect("tsumo", r0.Wins[0].Winner, big: true);
                    else if (r0.Type == RoundEndType.Ron) ShowEffect("ron", r0.Wins[0].Winner, big: true);
                    else ShowEffect("ryukyoku", -1, big: true);
                    _ = RevealResultAsync(end.Result);
                    break;
                case GameEnded g:
                    _finalResult = g.Result;
                    // スコアシートに 1 行足す(多すぎたら古いものから消す)
                    _scoreBook.Add(new ScoreBookEntry(_seatNames.ToArray(), g.Result.FinalScores.ToArray(), Settings.CreateRules().StartingPoints, g.Result.RoundsPlayed) { Keys = _seatKeys.ToArray(), StartedUtc = _gameStartedUtc, EndedUtc = DateTime.UtcNow });
                    if (_scoreBook.Count > MaxScoreBook) RemoveOldestScoreLocked();
                    ResumeLocked();   // 終局したら止めない(終局の画面は誰でも操作できる)
                    break;
            }
            CaptureViewsLocked();
        }
        Broadcast();
    }

    private async Task RevealResultAsync(RoundResult result)
    {
        try { await DelayAsync(Timing.ResultDelayOf(result)); }
        catch (OperationCanceledException) { return; }
        lock (_lock)
        {
            if (!ReferenceEquals(_roundResult, result)) return;
            _resultReady = true;
        }
        Broadcast();
        OpenGateIfAllReady();   // つながっている人がいない(全員切断中)なら、すぐ次の局へ
        // 押さない人がいても、しばらくしたら次の局へ進む
        try { await DelayAsync(Timing.ReadyTimeoutMs); }
        catch (OperationCanceledException) { return; }
        lock (_lock) if (!ReferenceEquals(_roundResult, result)) return;
        NextRound();
    }

    private void OpenGateIfAllReady()
    {
        lock (_lock)
        {
            if (_roundResult is null || !_resultReady || IsPaused) return;   // 止まっている間は次の局へ進まない(再開したら確かめ直す)
            // 特別なオートの人は押したことにする(席を離れている人を待たない)
            if (!_members.Where(m => m.IsConnected && !m.HasLeft && m.Forced is null).All(m => m.IsReady)) return;
        }
        NextRound();
    }

    private void NextRound()
    {
        lock (_lock)
        {
            _roundResult = null;
            _endOfRoundViews = new PlayerView?[4];
            foreach (var m in _members) m.IsReady = false;
        }
        Broadcast();
        // 次の局の演出を見せている間は止めておく(対局が終わっていれば待たない)
        bool over;
        lock (_lock) over = _finalResult is not null;
        if (Timing.RoundIntroMs <= 0 || over) Gate.Open();
        else _ = OpenGateAfterIntroAsync();
    }

    private async Task OpenGateAfterIntroAsync()
    {
        try { await DelayAsync(Timing.RoundIntroMs); }
        catch (OperationCanceledException) { return; }
        lock (_lock) if (_roundResult is not null) return;   // その間にまた局が終わることはないが、念のため
        Gate.Open();
    }

    /// <summary>今の場の状況を、全員分写しておく(エンジンが問い合わせ中・イベント中で、状態が変わらないときに呼ぶ)。</summary>
    internal void CaptureViews()
    {
        lock (_lock) CaptureViewsLocked();
    }

    private void CaptureViewsLocked()
    {
        if (_engine is null) return;
        for (int s = 0; s < _engine.State.PlayerCount; s++) _views[s] = PlayerView.Create(_engine.State, s);
        _currentSeat = _engine.State.CurrentSeat;
    }

    private int _currentSeat;

    // ───── 送る ─────

    /// <summary>部屋の全員に、対局の画面を送る。</summary>
    internal void Broadcast()
    {
        List<(string Id, BattleSnapshot Snapshot)> list;
        lock (_lock)
        {
            if (_engine is null) return;
            list = _members.Where(m => m.IsConnected && !m.HasLeft).Select(m => (m.PlayerId, SnapshotLocked(m))).ToList();
        }
        foreach (var (id, snapshot) in list) _sender.SendSnapshot(id, snapshot);
    }

    private void BroadcastRoom()
    {
        List<string> ids;
        lock (_lock) ids = _members.Where(m => m.IsConnected && !m.HasLeft).Select(m => m.PlayerId).ToList();
        foreach (var id in ids)
            if (StateFor(id) is { } state) _sender.SendRoom(id, state);
    }

    /// <summary>その人に送る対局の画面(その人が席 0 になるよう回す)。</summary>
    public BattleSnapshot? SnapshotFor(string playerId)
    {
        lock (_lock)
        {
            var m = _members.FirstOrDefault(x => x.PlayerId == playerId);
            return m is null || _engine is null ? null : SnapshotLocked(m);
        }
    }

    private long _snapshotVersion;   // 最後に作った画面・部屋の様子の番号(_lock の中で増やす)

    private BattleSnapshot SnapshotLocked(BattleMember m)
    {
        var rot = new SeatRotation(m.Seat, _engine?.State.PlayerCount ?? Settings.PlayerCount);
        var view = _roundResult is not null && _endOfRoundViews[m.Seat] is { } end ? end : _views[m.Seat];
        var agent = m.Agent;
        bool paused = IsPaused;
        var deadline = paused ? null : agent?.Deadline;   // 止まっている間は操作できない(ボタンも残り時間も出さない)
        return new BattleSnapshot
        {
            Version = ++_snapshotVersion,
            View = view is null ? null : rot.View(view),
            Turn = !paused && agent?.PendingTurn is { } t ? rot.Turn(t) : null,
            Call = !paused && agent?.PendingCall is { } c ? rot.Call(c) : null,
            Paused = paused,
            // 制限時間を過ぎたら負の値(過ぎた分)を送る。0 にすると、送り直したときに持ち時間が減っていないように見えてしまう
            RemainingMs = deadline is DateTime d ? (int)(d - DateTime.UtcNow).TotalMilliseconds : null,
            TimeLimitSeconds = Settings.TimeLimitSeconds,
            BankMs = m.BankMs,
            BankSeconds = Timing.BankMs(Settings) > 0 ? Settings.BankSeconds : 0,
            AiSupport = m.AiSupport,
            Forced = m.Forced,
            CurrentSeat = rot.Rel(_currentSeat),
            SeatNames = rot.List(_seatNames),
            SeatStyles = rot.List(SeatStylesLocked()),
            SeatIcons = rot.List(SeatIconsLocked()),
            SeatStamps = rot.List(SeatStampsLocked()),
            RoundResult = _roundResult is null ? null : rot.Result(_roundResult),
            IsResultReady = _resultReady,
            ScoresBeforeRound = rot.List(_scoresBeforeRound),
            FinalResult = _finalResult is null ? null : rot.Game(_finalResult),
            // スコアシートは終局の画面でしか使わないので、終局したときだけ付ける(対局中の 1 手ごとの画面を軽くする)
            ScoreBook = _finalResult is null ? [] : _scoreBook.ToArray(),
            ScoreBookLabel = _finalResult is null ? null : _scoreBookLabel,
            IsRunning = IsPlaying,
            WaitingForOthers = m.IsReady && _roundResult is not null,
            // 局の結果を出している間は、局が終わった時点の出来事(エンジンは次の局の配牌まで進み「東2局 開始」に変わるため)
            Log = _roundResult is not null && _endOfRoundLog is not null ? _endOfRoundLog : _log.ToArray(),
            Effect = _effect is null ? null : _effect with { Seat = _effect.Seat < 0 ? -1 : rot.Rel(_effect.Seat) },
            Seed = _seed,
            Error = _error,
        };
    }

    // ───── 補助 ─────

    /// <summary>席の順の、いま出ているスタンプ(出してから表示の時間が過ぎたもの・部屋を出た人・CPU の席は null)。</summary>
    private SeatStamp?[] SeatStampsLocked()
    {
        int count = _engine?.State.PlayerCount ?? Settings.PlayerCount;
        long now = Environment.TickCount64;
        return Enumerable.Range(0, count)
            .Select(s => _members.FirstOrDefault(m => m.Seat == s && !m.HasLeft) is { Stamp: { } st } m && now - m.StampAt < Timing.StampShowMs ? st : null)
            .ToArray();
    }

    /// <summary>席の順の見た目と声(部屋を出た人・CPU の席は null)。</summary>
    private SeatStyle?[] SeatStylesLocked()
    {
        int count = _engine?.State.PlayerCount ?? Settings.PlayerCount;
        return Enumerable.Range(0, count).Select(s => _members.FirstOrDefault(m => m.Seat == s && !m.HasLeft)?.Style).ToArray();
    }

    /// <summary>
    /// 席の順の、選んだアイコン(部屋を出た人・CPU の席は null)。管理者が選べるアイコンを決めている(<see cref="SeatStyle.Icons"/>)ときは、
    /// その管理者の席と、決めたアイコンだけを出す(「自分のみ」は空なので、ほかの人のアイコンは出さない)。
    /// </summary>
    private string?[] SeatIconsLocked()
    {
        int count = _engine?.State.PlayerCount ?? Settings.PlayerCount;
        var policies = _members.Where(m => !m.HasLeft && m.Style?.Icons is not null).ToList();
        var allowed = policies.SelectMany(m => m.Style!.Icons!).ToHashSet();
        return Enumerable.Range(0, count).Select(s =>
            _members.FirstOrDefault(m => m.Seat == s && !m.HasLeft) is { Icon: { } icon } m
            && (policies.Count == 0 || policies.Contains(m) || allowed.Contains(icon)) ? icon : null).ToArray();
    }

    private RemotePlayerAgent? AgentOf(string playerId)
    {
        lock (_lock) return _members.FirstOrDefault(m => m.PlayerId == playerId)?.Agent;
    }

    private bool IsHostLocked(string playerId) => _members.Any(m => m.PlayerId == playerId && m.IsHost);

    /// <summary>終局したところで、その人が部屋にいる(つながっている)なら、部屋主でなくても続けて対局を始められる。</summary>
    private bool CanContinueLocked(string playerId) =>
        _finalResult is not null && _members.Any(m => m.PlayerId == playerId && m.IsConnected && !m.HasLeft);

    /// <summary>部屋を作った人がいなくなったら、つながっている人の中で席が一番前の人に任せる。</summary>
    private void PassHostIfNeeded()
    {
        if (_members.Any(m => m.IsHost && m.IsConnected && !m.HasLeft)) return;
        foreach (var m in _members) m.IsHost = false;
        var next = _members.Where(m => m.IsConnected && !m.HasLeft).OrderBy(m => m.Seat).FirstOrDefault();
        if (next is not null) next.IsHost = true;
    }

    private void ShowEffect(string name, int seat, bool big = false) => _effect = new BattleEffect(++_effectId, name, seat, big);

    private void AddLog(string message)
    {
        _log.Add(message);
        if (_log.Count > 4) _log.RemoveAt(0);
    }

    private void Touch() => LastActivityUtc = DateTime.UtcNow;

    public static string CleanName(string? name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) name = "ゲスト";
        return name.Length > MaxNameLength ? name[..MaxNameLength] : name;
    }

    /// <summary>
    /// ほかの人と同じ名前なら、後ろに 2、3… を付けて見分けられるようにする(「ゲスト」「ゲスト2」)。
    /// 長さの上限を超えるときは、元の名前の後ろを削って数字を付ける。
    /// </summary>
    private string UniqueNameLocked(string name, string playerId)
    {
        var taken = _members.Where(m => m.PlayerId != playerId && !m.HasLeft).Select(m => m.Name).ToHashSet();
        if (!taken.Contains(name)) return name;
        for (int i = 2; ; i++)
        {
            var suffix = i.ToString();
            var baseName = name.Length + suffix.Length > MaxNameLength ? name[..(MaxNameLength - suffix.Length)] : name;
            var candidate = baseName + suffix;
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    public static string MeldName(MeldType t) => t switch
    {
        MeldType.Chi => "チー", MeldType.Pon => "ポン", MeldType.Ankan => "暗槓", _ => "カン",
    };
}
