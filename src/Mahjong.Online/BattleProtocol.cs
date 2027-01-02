using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Online;

/// <summary>対戦の設定(待機画面で部屋を作った人が選ぶ)。</summary>
/// <param name="Length">東風戦・東南戦。</param>
/// <param name="TimeLimitSeconds">1 手ごとに、打牌・鳴き・ロンを考えられる秒数(0 なら制限なし)。</param>
/// <param name="BankSeconds">1 人ごとの持ち時間(秒)。1 手の制限時間を超えた分をここから減らし、なくなったら時間切れ。対局ごとに戻る。</param>
public sealed record BattleSettings(GameLength Length = GameLength.Tonpuu, int TimeLimitSeconds = 15, int BankSeconds = 60)
{
    /// <summary>CPU の強さの既定値(全員 Lv2)。</summary>
    public static readonly IReadOnlyList<AiLevel> DefaultCpuLevels = [AiLevel.Efficiency, AiLevel.Efficiency, AiLevel.Efficiency, AiLevel.Efficiency];

    /// <summary>空いた席に入る CPU の強さ(席 0〜3 の順。CPU ごとに選ぶ。人が座っている席の分は使わない)。</summary>
    public IReadOnlyList<AiLevel> CpuLevels { get; init; } = DefaultCpuLevels;

    /// <summary>その席に入る CPU の強さ。</summary>
    public AiLevel CpuLevelOf(int seat) => CpuLevels is not null && seat >= 0 && seat < CpuLevels.Count ? CpuLevels[seat] : AiLevel.Efficiency;

    /// <summary>その席の CPU の強さだけを変えた設定。</summary>
    public BattleSettings WithCpuLevel(int seat, AiLevel level) =>
        this with { CpuLevels = Enumerable.Range(0, 4).Select(s => s == seat ? level : CpuLevelOf(s)).ToArray() };

    /// <summary>人数(4 人打ち・3 人打ち)。3 人打ちは雀魂準拠のルールで、部屋の席も 3 つになる。</summary>
    public int PlayerCount { get; init; } = 4;

    /// <summary>この設定で使うルール。</summary>
    public RuleSet CreateRules() => (PlayerCount == 3 ? RuleSet.Sanma : RuleSet.Default) with { Length = Length };

    /// <summary>待機画面で選べる制限時間(秒)。0 は制限なし。</summary>
    public static readonly int[] TimeLimitChoices = [10, 15, 20, 30, 0];

    /// <summary>待機画面で選べる持ち時間(秒)。0 は持ち時間なし。</summary>
    public static readonly int[] BankChoices = [0, 30, 60, 90, 120, 180];

    /// <summary>選べない値が来たら直す。</summary>
    public BattleSettings Normalize() => this with
    {
        TimeLimitSeconds = TimeLimitChoices.Contains(TimeLimitSeconds) ? TimeLimitSeconds : 15,
        BankSeconds = BankChoices.Contains(BankSeconds) ? BankSeconds : 60,
        CpuLevels = Enumerable.Range(0, 4).Select(s => Enum.IsDefined(CpuLevelOf(s)) ? CpuLevelOf(s) : AiLevel.Efficiency).ToArray(),
        Length = Enum.IsDefined(Length) ? Length : GameLength.Tonpuu,
        PlayerCount = PlayerCount == 3 ? 3 : 4,
    };
}

/// <summary>部屋の席 1 つ。</summary>
/// <param name="Seat">席の番号(0 が起家)。</param>
/// <param name="Name">座っている人の名前(空席なら null。対局中は CPU)。</param>
/// <param name="IsHost">部屋を作った人か。</param>
/// <param name="IsConnected">接続中か(切断中は CPU が代わりに打つ)。</param>
/// <param name="AiSupport">AI サポート(おすすめの牌を枠で教える)を使うか。人ごとに待機画面で選び、ほかの人にも見える。</param>
/// <param name="Forced">特別なオート(管理者がオートにした・時間切れが続いた)で AI が代わりに打っていれば、その設定。</param>
public sealed record SeatInfo(int Seat, string? Name, bool IsHost, bool IsConnected, bool AiSupport = false, ForcedAuto? Forced = null);

/// <summary>
/// 特別なオート: 対戦の管理者が参加者を選んで、その人の席を AI に打たせる(手が離せない用事が入ったときなどに一時的に使う)。
/// 時間切れのツモ切りが続いたときも、これで CPU に切り替える(<paramref name="ByTimeout"/>)。AI はサーバーで打つので、その人の画面が閉じていても止まらない。
/// </summary>
/// <param name="Level">打つ AI の強さ(Lv1〜5。Mahjong.AI の AiLevel)。</param>
/// <param name="CanRelease">その人が自分で解除できるか(true なら、その人の画面に「解除する」ボタンを出す)。</param>
/// <param name="ByTimeout">時間切れが続いたので切り替えたものか(管理者が決めたものではない。いつでも解除できる)。</param>
public sealed record ForcedAuto(int Level = 3, bool CanRelease = true, bool ByTimeout = false)
{
    /// <summary>時間切れのツモ切りがこの回数続いたら、CPU に切り替える。</summary>
    public const int TimeoutTurnsToCpu = 2;

    /// <summary>時間切れが続いたときに打つ CPU の強さ(切断したときと同じ Lv2)。</summary>
    public const int TimeoutLevel = 2;

    /// <summary>強さを Lv1〜5 に直す。</summary>
    public ForcedAuto Normalize() => this with { Level = Math.Clamp(Level, 1, 5) };
}

/// <summary>待機画面に出す部屋の様子。</summary>
/// <param name="Code">部屋番号(4 桁)。</param>
/// <param name="YourSeat">受け取った人の席。</param>
/// <param name="IsPlaying">対局中か。</param>
public sealed record RoomState(string Code, IReadOnlyList<SeatInfo> Seats, BattleSettings Settings, int YourSeat, bool IsPlaying)
{
    public bool IsHost => Seats.FirstOrDefault(s => s.Seat == YourSeat)?.IsHost ?? false;   // 席が並びに無いとき(人数を減らした直後など)も落ちない

    /// <summary>部屋主が手で入れたスコアシートの行(<see cref="ManualScoreBook"/>。入れていなければ空)。</summary>
    public IReadOnlyList<ScoreBookEntry> ManualScoreBook { get; init; } = [];

    /// <summary>部屋主が手で入れた「部屋番号：」(入れていなければ null)。</summary>
    public string? ScoreBookLabel { get; init; }

    public int HumanCount => Seats.Count(s => s.Name is not null);

    /// <summary>作った順の番号(<see cref="BattleSnapshot.Version"/> と同じ数え方。0 は番号なし)。ブラウザは手元より古い番号のものを捨てる。</summary>
    public long Version { get; init; }
}

/// <summary>
/// 管理者だけが決められる、その席の声と、部屋のほかの人が使えるもの。管理者が「みんなにも」「自分のみ」を選んだものだけサーバーが預かり、
/// 部屋の全員の画面に送る。ID は Mahjong.Web の OwnerIcons・VoiceSettings・Stamps のもの(null は「初期設定」=URL の設定のまま)。
/// 管理者の画面では、自分の席の分は自分が使えるもの(「自分のみ」でも使える)になる。
/// </summary>
/// <param name="Voice">その席の鳴き・和了の掛け声(「みんなにも」のとき、ほかの人の画面でもこの声)。</param>
/// <param name="YakuVoice">その席が和了したときの役の読み上げの声。</param>
/// <param name="TextStamps">吹き出しのスタンプ(文字のスタンプ)を使えるか(true 使える・false 使えない・null 初期設定=URL の設定のまま)。</param>
/// <param name="Stamps">使えるキャラクタースタンプの ID(URL の設定の代わりに、これだけを使える。空は 1 つも使えない。null は初期設定)。</param>
/// <param name="Icons">選べるアイコンの ID(URL の設定の代わりに、これだけを選べる。空は 1 つも選べない。null は初期設定)。</param>
/// <param name="Auto">オートのボタンを出すか(true 部屋の全員に出す・false 全員のオートを止めてボタンを消す・null 初期設定=出す)。</param>
/// <param name="AutoLevel">オートの強さ(Lv1〜5。<paramref name="Auto"/> が true のときだけ)。</param>
/// <param name="AiSupport">AI サポートのボタンを使えるか(true 使える(待機画面で選んでいなくても)・false 使えない(ボタンを消す)・null 初期設定)。</param>
public sealed record SeatStyle(string? Voice = null, string? YakuVoice = null,
    bool? TextStamps = null, IReadOnlyList<string>? Stamps = null, IReadOnlyList<string>? Icons = null,
    bool? Auto = null, int? AutoLevel = null, bool? AiSupport = null)
{
    /// <summary>キャラクタースタンプ・アイコンの数の上限(送られてくる量を抑える)。</summary>
    public const int MaxStamps = 32;

    /// <summary>オートの強さの範囲(Mahjong.AI の AiLevel の Lv1〜5)。</summary>
    public const int MinAutoLevel = 1, MaxAutoLevel = 5;

    /// <summary>
    /// ID に使える文字(英小文字・数字・_、24 文字まで)だけを残す(スタンプ・アイコンは重なりを除き、多すぎたら切る)。何も決めていなければ null。
    /// </summary>
    public SeatStyle? Normalize()
    {
        static string? Id(string? s) => SeatStamp.IsValidId(s) ? s : null;
        static string[]? Ids(IReadOnlyList<string>? ids) => ids?.Where(SeatStamp.IsValidId).Distinct().Take(MaxStamps).ToArray();
        // オートの強さ(Lv1〜5)は、オートを出すときだけ持つ
        int? level = Auto == true && AutoLevel is >= MinAutoLevel and <= MaxAutoLevel ? AutoLevel : null;
        var n = new SeatStyle(Id(Voice), Id(YakuVoice), TextStamps, Ids(Stamps), Ids(Icons), Auto, level, AiSupport);
        return n.Voice is null && n.YakuVoice is null && n.TextStamps is null && n.Stamps is null && n.Icons is null && n.Auto is null && n.AiSupport is null ? null : n;
    }

    /// <summary>中身で比べる(スタンプ・アイコンの ID は並びも含めて比べる。null(初期設定)と空(1 つも使えない)は別)。</summary>
    public bool Equals(SeatStyle? other) =>
        other is not null && Voice == other.Voice && YakuVoice == other.YakuVoice && TextStamps == other.TextStamps
        && SameIds(Stamps, other.Stamps) && SameIds(Icons, other.Icons) && Auto == other.Auto && AutoLevel == other.AutoLevel
        && AiSupport == other.AiSupport;

    private static bool SameIds(IReadOnlyList<string>? a, IReadOnlyList<string>? b) => (a is null) == (b is null) && (a ?? []).SequenceEqual(b ?? []);

    public override int GetHashCode() =>
        HashCode.Combine(Voice, YakuVoice, TextStamps, Stamps is null ? null : string.Join(",", Stamps), Icons is null ? null : string.Join(",", Icons), Auto, HashCode.Combine(AutoLevel, AiSupport));
}

/// <summary>
/// 席に出ているスタンプ。Serial は部屋で出した順の番号で、番号が変わったら新しく出たもの(同じスタンプを続けて出しても分かる)。
/// ID は Mahjong.Web の Stamps のもの。
/// </summary>
public sealed record SeatStamp(string Id, int Serial)
{
    /// <summary>ID に使える文字(英小文字・数字・_、24 文字まで)だけか。</summary>
    public static bool IsValidId(string? id) =>
        id is { Length: > 0 and <= 24 } && id.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_');
}

/// <summary>
/// 部屋で終わった対局 1 つ分の記録(スコアシートの 1 行)。同じ部屋で続けて対局すると、サーバーが終局のたびに足していく。
/// 席の順(0 が起家)のままで、受け取る人に合わせて回さない(スコアシートは名前で列を分ける)。
/// </summary>
/// <param name="Names">席 0〜3 の名前(3 人打ちは 3 人分。CPU は「CPU1」など)。</param>
/// <param name="FinalScores">席 0〜3 の終局の持ち点。</param>
/// <param name="StartingPoints">その対局の持ち点の初期値(4 人打ち 25000・3 人打ち 35000)。スコアシートの「+」「−」はここからの増減。</param>
/// <param name="RoundsPlayed">その対局の局数。</param>
public sealed record ScoreBookEntry(IReadOnlyList<string> Names, IReadOnlyList<int> FinalScores, int StartingPoints, int RoundsPlayed)
{
    /// <summary>
    /// 席 0〜3 の人を見分ける印(スコアシートの列を分けるのに使う)。人は部屋に初めて入った順の番号(「p1」など。抜けて入り直しても同じ)、
    /// CPU は「cpu:」と名前。名前だけで分けると、抜けた人と同じ名前の人が後から入ったときに同じ列になってしまうため。
    /// つなぎ直しに使う ID は送らない。古いサーバーからは届かない(null なら名前で分ける)。
    /// </summary>
    public IReadOnlyList<string>? Keys { get; init; }

    /// <summary>その対局を始めた時刻(UTC)。スコアシートの日付の「〇:〇〇～」に使う。古いサーバーからは届かない(null)。</summary>
    public DateTime? StartedUtc { get; init; }

    /// <summary>その対局が終わった時刻(UTC)。スコアシートの日付の「～〇:〇〇」に使う。古いサーバーからは届かない(null)。</summary>
    public DateTime? EndedUtc { get; init; }

    /// <summary>
    /// 部屋主が待機画面で手で入れた記録か(別の日の対局の点を入れて、その続きから対局するとき)。手で入れた記録は <see cref="Keys"/> が無く、
    /// スコアシートは名前で列を分ける(あとの対局で同じ名前の人がいれば、その人の列につなげる)。
    /// </summary>
    public bool IsManual { get; init; }
}

/// <summary>
/// 待機画面で部屋主が手で入れたスコアシート(別の日の対局の点など)。サーバーは部屋のスコアシートの前にこれを置き、
/// この部屋で対局すると、その続きの行として足していく。
/// </summary>
/// <param name="Entries">手で入れた行(古い順。空なら手で入れた記録を消す)。</param>
/// <param name="Label">スコアシートの「部屋番号：」に書く番号(null・空ならこの部屋の番号)。</param>
public sealed record ManualScoreBook(IReadOnlyList<ScoreBookEntry> Entries, string? Label)
{
    /// <summary>手で入れられる行の数。</summary>
    public const int MaxRows = 20;

    /// <summary>名前・部屋番号の長さ(文字)。</summary>
    public const int MaxNameLength = 12, MaxLabelLength = 12;
}

/// <summary>演出 1 回分(Mahjong.Web の EffectInfo と同じ意味)。</summary>
public sealed record BattleEffect(int Id, string Name, int Seat, bool IsBig);

/// <summary>
/// 対局中の画面 1 枚分の情報。受け取る人が常に席 0(手前)になるよう、席の番号を回してある。
/// 対局の状態が変わるたびに、サーバーが人ごとに作って送る。
/// </summary>
public sealed record BattleSnapshot
{
    /// <summary>
    /// 画面を作った順の番号(部屋ごとに 1 から増える。0 は番号なし)。別々のスレッドから送った画面は届く順が入れ替わることがあるので、
    /// ブラウザは手元の画面より古い番号の画面を捨てる(古い画面で手番の入力待ちが消え、制限時間なしの対局が止まるのを防ぐ)。
    /// </summary>
    public long Version { get; init; }

    /// <summary>受け取る人から見た場の状況(席 0 が自分)。</summary>
    public PlayerView? View { get; init; }

    /// <summary>自分の手番の入力待ちなら、その合法手。</summary>
    public TurnOptions? Turn { get; init; }

    /// <summary>鳴き・ロンの入力待ちなら、その合法手。</summary>
    public CallOptions? Call { get; init; }

    /// <summary>入力待ちの残り時間(ミリ秒。制限時間を過ぎたら負の値で、持ち時間をその分使っている。制限なし・入力待ちでなければ null)。</summary>
    public int? RemainingMs { get; init; }

    /// <summary>制限時間(秒。0 なら制限なし)。</summary>
    public int TimeLimitSeconds { get; init; }

    /// <summary>自分の持ち時間の残り(ミリ秒。入力待ちの間は、1 手の制限時間を過ぎてから減っていく)。</summary>
    public int BankMs { get; init; }

    /// <summary>持ち時間の設定(秒。0 なら持ち時間なし)。</summary>
    public int BankSeconds { get; init; }

    /// <summary>自分が AI サポートを使うか。</summary>
    public bool AiSupport { get; init; }

    /// <summary>自分の席が特別なオート(AI が代わりに打っている)なら、その設定(画面を暗くして「オート操作中」と出す)。</summary>
    public ForcedAuto? Forced { get; init; }

    /// <summary>管理者が対局を一時停止しているか(止まっている間は誰も打てず、制限時間も進まない。Turn・Call・RemainingMs は送らない)。</summary>
    public bool Paused { get; init; }

    /// <summary>手番の席(席 0 が自分)。</summary>
    public int CurrentSeat { get; init; }

    /// <summary>席 0〜3 の名前(席 0 が自分。3 人打ちは 3 人分)。</summary>
    public IReadOnlyList<string> SeatNames { get; init; } = [];

    /// <summary>席 0〜3 の声と、部屋のほかの人が使えるもの(席 0 が自分。管理者が「みんなにも」「自分のみ」を選んだ席だけ入り、ほかは null)。</summary>
    public IReadOnlyList<SeatStyle?> SeatStyles { get; init; } = [];

    /// <summary>席 0〜3 の人が選んだアイコンの ID(席 0 が自分。選んでいない席・CPU・管理者が選べなくしたアイコンは null)。</summary>
    public IReadOnlyList<string?> SeatIcons { get; init; } = [];

    /// <summary>席 0〜3 に出ているスタンプ(出してから表示の時間が過ぎた席・出していない席は null)。</summary>
    public IReadOnlyList<SeatStamp?> SeatStamps { get; init; } = [];

    public RoundResult? RoundResult { get; init; }

    /// <summary>和了・流局の演出が終わり、結果を出してよいか。</summary>
    public bool IsResultReady { get; init; }

    public IReadOnlyList<int> ScoresBeforeRound { get; init; } = [];

    public GameResult? FinalResult { get; init; }

    /// <summary>
    /// この部屋で終わった対局の記録(古い順。2 つ以上あれば、2 戦目以降の終局のあとにスコアシートを出す)。
    /// 終局の画面でしか使わないので、終局したあとの画面にだけ付く(対局中は空)。
    /// </summary>
    public IReadOnlyList<ScoreBookEntry> ScoreBook { get; init; } = [];

    /// <summary>スコアシートの「部屋番号：」に書く番号(部屋主が手で入れたもの。null ならこの部屋の番号)。</summary>
    public string? ScoreBookLabel { get; init; }

    public bool IsRunning { get; init; }

    /// <summary>自分は「次へ」を押して、ほかの人を待っているか。</summary>
    public bool WaitingForOthers { get; init; }

    public IReadOnlyList<string> Log { get; init; } = [];

    public BattleEffect? Effect { get; init; }

    public int Seed { get; init; }

    public string? Error { get; init; }
}

/// <summary>サーバー(SignalR のハブ)のメソッド名と、ブラウザが受け取るメッセージの名前。</summary>
/// <summary>管理者の合言葉を確かめる URL(<see cref="BattleHubNames.OwnerVerifyPath"/>)に送る本文。</summary>
public sealed record OwnerVerifyRequest(string? Key);

public static class BattleHubNames
{
    /// <summary>ハブの URL(サーバーの基準 URL からの相対パス)。</summary>
    public const string Path = "/hub/battle";

    /// <summary>
    /// 管理者の合言葉を確かめるだけの URL(POST。本文は <see cref="OwnerVerifyRequest"/>、返事は合っていれば true)。
    /// 通常モード・ヒロインモードはハブにつながないので、対局中に合言葉を入れたときはこちらで確かめる。
    /// </summary>
    public const string OwnerVerifyPath = "/owner/verify";

    // ブラウザ → サーバー
    public const string CreateRoom = nameof(CreateRoom);
    public const string JoinRoom = nameof(JoinRoom);
    public const string UpdateSettings = nameof(UpdateSettings);
    public const string StartGame = nameof(StartGame);
    public const string SubmitTurn = nameof(SubmitTurn);
    public const string SubmitCall = nameof(SubmitCall);
    public const string Ready = nameof(Ready);
    public const string LeaveRoom = nameof(LeaveRoom);
    public const string SetAiSupport = nameof(SetAiSupport);
    public const string SetSeatStyle = nameof(SetSeatStyle);
    public const string SendStamp = nameof(SendStamp);
    public const string SetIcon = nameof(SetIcon);
    public const string SetCpuLevels = nameof(SetCpuLevels);
    public const string SetForcedAuto = nameof(SetForcedAuto);
    public const string ReleaseForcedAuto = nameof(ReleaseForcedAuto);
    public const string SetPaused = nameof(SetPaused);
    public const string SetManualScoreBook = nameof(SetManualScoreBook);

    // サーバー → ブラウザ
    public const string RoomUpdated = nameof(RoomUpdated);
    public const string SnapshotUpdated = nameof(SnapshotUpdated);
    public const string RoomClosed = nameof(RoomClosed);
}

/// <summary>部屋に入る操作の結果。</summary>
/// <param name="Error">入れなかった理由(入れたら null)。</param>
public sealed record JoinResult(RoomState? Room, string? Error);
