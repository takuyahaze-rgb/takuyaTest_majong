using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>前の形の管理者の設定の、項目ごとの効かせ方(端末に保存した前の形を読むときだけ使う)。</summary>
public enum OwnerScope
{
    /// <summary>初期設定(管理者画面で決めた URL の設定のまま)。</summary>
    Default,
    /// <summary>みんなにも(部屋の全員の端末で使える・聞こえる)。</summary>
    Everyone,
    /// <summary>自分のみ(管理者の端末だけで使える・聞こえる)。</summary>
    OnlyMe,
}

/// <summary>管理者の設定の、オートのボタンの出し方(自分の画面と参加者の画面で別々に決める)。</summary>
public enum OwnerAuto
{
    /// <summary>初期設定(いつもどおりボタンを出し、強さは URL の設定)。</summary>
    Default,
    /// <summary>出す(強さは管理者が選んだもの)。オートを始めさせはしない。</summary>
    Show,
    /// <summary>無くす(オート中の人もやめさせてから、ボタンを消す)。</summary>
    Hide,
}

/// <summary>
/// 管理者の設定の片側(「自分の画面」=管理者の端末、または「参加者の画面」=管理者以外の人の端末)。どの項目も null は初期設定(URL の設定のまま)。
/// </summary>
/// <param name="Voice">管理者のポン・ロンなどの掛け声の声の ID(参加者の側で null は、参加者それぞれの URL の設定の声)。</param>
/// <param name="YakuVoice">管理者が和了したときの役の読み上げの声の ID。</param>
/// <param name="TextStamps">吹き出しのスタンプを使えるか。</param>
/// <param name="Stamps">使えるキャラクタースタンプの ID(空は 1 つも使えない)。</param>
/// <param name="Icons">選べるアイコンの ID(空は 1 つも選べない。参加者の側でも、管理者が選んだアイコンは参加者の画面に出る)。</param>
/// <param name="Auto">オートのボタンの出し方(初期設定・出す・無くす)。</param>
/// <param name="AutoLevel">オートを出すときの強さ(初期設定に戻しても覚えておく)。</param>
/// <param name="AiSupport">AI サポートのボタンを使えるか(true 使える・false 使えない)。</param>
public sealed record OwnerSide(string? Voice = null, string? YakuVoice = null, bool? TextStamps = null,
    IReadOnlyList<string>? Stamps = null, IReadOnlyList<string>? Icons = null,
    OwnerAuto Auto = OwnerAuto.Default, Mahjong.AI.AiLevel? AutoLevel = null, bool? AiSupport = null)
{
    /// <summary>オートのボタンの出し方を変える(強さをまだ選んでいなければ <paramref name="usual"/>(URL の設定の強さ)を選んでおく)。</summary>
    public OwnerSide WithAuto(OwnerAuto auto, Mahjong.AI.AiLevel usual) => this with { Auto = auto, AutoLevel = AutoLevel ?? usual };

    /// <summary>何も変えない(すべて初期設定)。</summary>
    public static readonly OwnerSide None = new();

    /// <summary>キャラクタースタンプを選び始める(まだ選んでいなければ <paramref name="usual"/>(URL の設定で使えるもの)を選んでおく)。null で初期設定に戻す。</summary>
    public OwnerSide ChooseStamps(bool choose, IEnumerable<string>? usual) =>
        this with { Stamps = !choose ? null : Stamps ?? global::Mahjong.Web.Game.Stamps.KnownCharacterIds(usual) };

    /// <summary>そのキャラクタースタンプを選ぶ・外す(並びは Stamps.All の順。全部外すと「1 つも使えない」)。</summary>
    public OwnerSide ToggleStamp(string stampId, IEnumerable<string>? usual = null) =>
        this with { Stamps = global::Mahjong.Web.Game.Stamps.KnownCharacterIds(Toggle(Stamps ?? usual, stampId)) };

    /// <summary>そのキャラクタースタンプを選んでいるか。</summary>
    public bool Unlocks(string stampId) => Stamps?.Contains(stampId) == true;

    /// <summary>アイコンを選び始める(まだ選んでいなければ <paramref name="usual"/> を選んでおく)。false で初期設定に戻す。</summary>
    public OwnerSide ChooseIcons(bool choose, IEnumerable<string>? usual) =>
        this with { Icons = !choose ? null : Icons ?? OwnerIcons.KnownIds(usual) };

    /// <summary>そのアイコンを選ぶ・外す(並びは OwnerIcons.All の順。全部外すと「1 つも選べない」)。</summary>
    public OwnerSide ToggleIcon(string iconId, IEnumerable<string>? usual = null) =>
        this with { Icons = OwnerIcons.KnownIds(Toggle(Icons ?? usual, iconId)) };

    /// <summary>そのアイコンを選んでいるか。</summary>
    public bool HasIcon(string iconId) => Icons?.Contains(iconId) == true;

    private static HashSet<string> Toggle(IEnumerable<string>? ids, string id)
    {
        var set = (ids ?? []).ToHashSet();
        if (!set.Remove(id)) set.Add(id);
        return set;
    }

    /// <summary>中身で比べる(スタンプ・アイコンの ID は並びも含めて比べる。null(初期設定)と空は別)。</summary>
    public bool Equals(OwnerSide? other) =>
        other is not null && Voice == other.Voice && YakuVoice == other.YakuVoice && TextStamps == other.TextStamps
        && SameIds(Stamps, other.Stamps) && SameIds(Icons, other.Icons) && Auto == other.Auto && AutoLevel == other.AutoLevel
        && AiSupport == other.AiSupport;

    internal static bool SameIds(IReadOnlyList<string>? a, IReadOnlyList<string>? b) => (a is null) == (b is null) && (a ?? []).SequenceEqual(b ?? []);

    public override int GetHashCode() => HashCode.Combine(Voice, YakuVoice, TextStamps, OwnerStyle.Ids(Stamps), OwnerStyle.Ids(Icons), Auto, HashCode.Combine(AutoLevel, AiSupport));
}

/// <summary>
/// 合言葉を入れた管理者だけが決められる設定(管理者の端末に保存する)。「自分の画面」(<see cref="Mine"/>)と「参加者の画面」(<see cref="Others"/>)を
/// 別々に決める(参加者のスタンプを減らしても、自分は使えるようにできる。オートも自分だけ使う・参加者だけ無くす などができる)。
/// 管理者が出したスタンプ・選んだアイコンは、参加者が使えなくても参加者の画面に出る。
/// </summary>
public sealed record OwnerStyle(OwnerSide Mine, OwnerSide Others)
{
    /// <summary>何も変えない設定。</summary>
    public static readonly OwnerStyle None = new(OwnerSide.None, OwnerSide.None);

    /// <summary>片側を変えた設定(<paramref name="others"/> が true なら参加者の画面、false なら自分の画面)。</summary>
    public OwnerStyle WithSide(bool others, OwnerSide side) => others ? this with { Others = side } : this with { Mine = side };

    /// <summary>片側(<paramref name="others"/> が true なら参加者の画面)。</summary>
    public OwnerSide Side(bool others) => others ? Others : Mine;


    /// <summary>管理者の端末で使うもの(自分の画面)。何も決めていなければ null。</summary>
    public SeatStyle? Style => ToSeat(Mine);

    /// <summary>サーバーに預けて、参加者の端末に効かせるもの(参加者の画面)。何も無ければ null。</summary>
    public SeatStyle? Shared => ToSeat(Others);

    /// <summary>その画面の設定を、席の設定にする(オートは、出すときだけ強さも入れる)。</summary>
    private static SeatStyle? ToSeat(OwnerSide s) => new SeatStyle(s.Voice, s.YakuVoice, s.TextStamps, s.Stamps, s.Icons,
        s.Auto switch { OwnerAuto.Show => true, OwnerAuto.Hide => false, _ => null },
        s.Auto == OwnerAuto.Show && s.AutoLevel is { } lv ? (int)lv : null, s.AiSupport).Normalize();

    /// <summary>
    /// 端末に保存する形(m.v=zundamon;m.y=;m.t=on;m.c=zundamon_1;m.i=;m.a=s;m.al=5;m.ai=on;o.v=;o.y=;o.t=off;o.c=-;o.i=;o.a=h;o.al=;o.ai=off)。m. が自分の画面、o. が参加者の画面。
    /// どれも空は初期設定。t= は on・off、c=・i= は - が 1 つも選ばない。a= はオートで s(出す)・h(無くす)、al= はオートの強さ(Lv1〜5)、
    /// ai= は AI サポートで on(使える)・off(使えない)。
    /// </summary>
    public string Format() => $"{FormatSide("m", Mine)};{FormatSide("o", Others)}";

    private static string FormatSide(string p, OwnerSide s) =>
        $"{p}.v={s.Voice};{p}.y={s.YakuVoice};{p}.t={s.TextStamps switch { true => "on", false => "off", null => "" }};{p}.c={Ids(s.Stamps)};{p}.i={Ids(s.Icons)};" +
        $"{p}.a={s.Auto switch { OwnerAuto.Show => "s", OwnerAuto.Hide => "h", _ => "" }};{p}.al={(s.AutoLevel is { } lv ? ((int)lv).ToString() : "")};" +
        $"{p}.ai={OnOff(s.AiSupport)}";

    private static string OnOff(bool? on) => on switch { true => "on", false => "off", null => "" };

    private const string NoIds = "-";

    internal static string Ids(IReadOnlyList<string>? ids) => ids is null ? "" : ids.Count == 0 ? NoIds : string.Join(",", ids);

    /// <summary>
    /// 保存した形から読む(壊れていたら、読めた分だけ)。オートを両方の画面に同じものを効かせていたころの as=・al= は、両方の画面のオートとして読む。
    /// 前の形の「初期設定・みんなにも・自分のみ」(vs=;v=;…)は、
    /// みんなにもを両方の画面に、自分のみを自分の画面にして参加者の画面は「使えない」(声は変えない)として読む。
    /// その前の形(h=;v=;y=;t=;c=;s=)は、s= に入っていた項目をみんなにも、ほかの選んでいた項目を自分のみとして読む。
    /// </summary>
    public static OwnerStyle Parse(string? text)
    {
        var values = (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0])
            .ToDictionary(g => g.Key, g => g.First()[1]);
        string? Get(string key) => values.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
        string? Id(string key) => SeatStamp.IsValidId(Get(key)) ? Get(key) : null;
        IReadOnlyList<string>? List(string key, Func<IEnumerable<string>, IReadOnlyList<string>> known) => Get(key) switch
        {
            null => null,
            NoIds => [],
            var c => known(c.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) is { Count: > 0 } ids ? ids : null,
        };
        IReadOnlyList<string>? StampList(string key) => List(key, ids => global::Mahjong.Web.Game.Stamps.KnownCharacterIds(ids));
        static OwnerAuto AutoOf(string? code) => code switch { "s" => OwnerAuto.Show, "h" => OwnerAuto.Hide, _ => OwnerAuto.Default };
        Mahjong.AI.AiLevel? LevelOf(string key) => int.TryParse(Get(key), out int lv) && CpuSettings.Levels.Contains((Mahjong.AI.AiLevel)lv) ? (Mahjong.AI.AiLevel)lv : null;
        var auto = AutoOf(Get("as"));   // オートを両方の画面に同じものを効かせていたころの形
        var autoLevel = LevelOf("al");

        if (values.Keys.Any(k => k.StartsWith("m.") || k.StartsWith("o.")))
        {
            OwnerSide ReadSide(string p) => new(Id($"{p}.v"), Id($"{p}.y"),
                Get($"{p}.t") switch { "on" => true, "off" => false, _ => null },
                StampList($"{p}.c"), List($"{p}.i", OwnerIcons.KnownIds),
                values.ContainsKey($"{p}.a") ? AutoOf(Get($"{p}.a")) : auto,
                values.ContainsKey($"{p}.al") ? LevelOf($"{p}.al") : autoLevel,
                Get($"{p}.ai") switch { "on" => true, "off" => false, _ => null });
            return new OwnerStyle(ReadSide("m"), ReadSide("o"));
        }

        // 前の形(初期設定・みんなにも・自分のみ)と、その前の形
        var stamps = StampList("c");
        string? voice = Id("v"), yakuVoice = Id("y");
        OwnerScope vs, ys, ts, cs, @is = OwnerScope.Default;
        IReadOnlyList<string>? icons = null;
        if (!values.ContainsKey("vs") && values.ContainsKey("s"))
        {
            var codes = (Get("s") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            if (Get("s") == "1") codes = ["v", "y"];
            OwnerScope Old(string code, bool chosen) => !chosen ? OwnerScope.Default : codes.Contains(code) ? OwnerScope.Everyone : OwnerScope.OnlyMe;
            (vs, ys, ts, cs) = (Old("v", voice is not null), Old("y", yakuVoice is not null), Old("t", Get("t") is "1" or "on"), Old("c", stamps is not null));
        }
        else
        {
            static OwnerScope ScopeOf(string? code) => code switch { "e" => OwnerScope.Everyone, "m" => OwnerScope.OnlyMe, _ => OwnerScope.Default };
            (vs, ys, ts, cs, @is) = (ScopeOf(Get("vs")), ScopeOf(Get("ys")), ScopeOf(Get("ts")), ScopeOf(Get("cs")), ScopeOf(Get("is")));
            icons = List("i", OwnerIcons.KnownIds);
        }
        T? MineOf<T>(OwnerScope s, T? value) where T : class => s == OwnerScope.Default ? null : value;
        T? OthersOf<T>(OwnerScope s, T? value, T? none) where T : class => s switch { OwnerScope.Everyone => value, OwnerScope.OnlyMe => none, _ => null };
        var mine = new OwnerSide(MineOf(vs, voice), MineOf(ys, yakuVoice), ts == OwnerScope.Default ? null : true,
            MineOf(cs, stamps ?? []), MineOf(@is, icons ?? []), auto, autoLevel);
        var others = new OwnerSide(OthersOf(vs, voice, null), OthersOf(ys, yakuVoice, null),
            ts switch { OwnerScope.Everyone => true, OwnerScope.OnlyMe => false, _ => null },
            OthersOf<IReadOnlyList<string>>(cs, stamps ?? [], []), OthersOf<IReadOnlyList<string>>(@is, icons ?? [], []), auto, autoLevel);
        return new OwnerStyle(mine, others);
    }
}

/// <summary>対局の画面で、席ごとの声と、使えるスタンプ・アイコンを決める(管理者が決めたもの。無ければ初期設定=URL の設定)。</summary>
public static class OwnerStyles
{
    /// <summary>
    /// その席(席 0 が自分)の管理者の設定。自分が管理者なら、自分の席は自分の設定(「自分のみ」でも使える)。
    /// ほかの席は、サーバーから届いたもの(管理者が「みんなにも」「自分のみ」を選んだ席だけ)。
    /// </summary>
    public static SeatStyle? Of(int seat, IReadOnlyList<SeatStyle?> shared, bool isOwner, OwnerStyle own) =>
        seat == 0 && isOwner ? own.Style : seat >= 0 && seat < shared.Count ? shared[seat] : null;

    /// <summary>その席の鳴き・和了の掛け声の声(決めていなければ <paramref name="usual"/>)。</summary>
    public static VoiceStyle VoiceOf(SeatStyle? style, VoiceStyle usual) => Find(style?.Voice) ?? usual;

    /// <summary>その席が和了したときの役の読み上げの声(決めていなければ <paramref name="usual"/>)。</summary>
    public static VoiceStyle YakuVoiceOf(SeatStyle? style, VoiceStyle usual) => Find(style?.YakuVoice) ?? usual;

    /// <summary>吹き出しのスタンプを使えるか(席のどれか(自分の席が先)が決めていればそれ、無ければ URL の設定)。</summary>
    public static bool TextStampsOn(bool byUrl, IEnumerable<SeatStyle?> seats) =>
        seats.Select(s => s?.TextStamps).FirstOrDefault(t => t is not null) ?? byUrl;

    /// <summary>使えるキャラクタースタンプ(席のどれか(自分の席が先)が決めていればそれ、無ければ URL の設定で選ばれたもの)。</summary>
    public static IReadOnlySet<string> CharacterStampsOn(IEnumerable<string> byUrl, IEnumerable<SeatStyle?> seats) =>
        (seats.Select(s => s?.Stamps).FirstOrDefault(s => s is not null) ?? byUrl).ToHashSet();

    /// <summary>選べるアイコン(席のどれか(自分の席が先)が決めていればそれ、無ければ URL の設定で選べるもの。並びは OwnerIcons.All の順)。</summary>
    public static IReadOnlyList<OwnerIcon> IconsOn(IEnumerable<string> byUrl, IEnumerable<SeatStyle?> seats)
    {
        var ids = (seats.Select(s => s?.Icons).FirstOrDefault(s => s is not null) ?? byUrl).ToHashSet();
        return OwnerIcons.All.Where(i => ids.Contains(i.Id)).ToArray();
    }

    /// <summary>自分の席に出すアイコン(選んだアイコンが、いま選べるものに入っていなければ出さない)。</summary>
    public static OwnerIcon? IconOf(string? chosen, IEnumerable<OwnerIcon> available) => available.FirstOrDefault(i => i.Id == chosen);

    /// <summary>オートのボタンを出すか(席のどれか(自分の席が先)が決めていればそれ、無ければ出す)。</summary>
    public static bool AutoOn(IEnumerable<SeatStyle?> seats) => seats.Select(s => s?.Auto).FirstOrDefault(a => a is not null) ?? true;

    /// <summary>AI サポートのボタンを使えるか(席のどれか(自分の席が先)が決めていればそれ、無ければ <paramref name="usual"/>)。</summary>
    public static bool AiSupportOn(bool usual, IEnumerable<SeatStyle?> seats) =>
        seats.Select(s => s?.AiSupport).FirstOrDefault(a => a is not null) ?? usual;

    /// <summary>オートの強さ(オートを出すと決めた席の強さ、無ければ <paramref name="usual"/> = URL の設定)。</summary>
    public static Mahjong.AI.AiLevel AutoLevelOf(IEnumerable<SeatStyle?> seats, Mahjong.AI.AiLevel usual) =>
        seats.Select(s => s?.Auto == true ? s.AutoLevel : null).FirstOrDefault(l => l is not null) is int lv
        && CpuSettings.Levels.Contains((Mahjong.AI.AiLevel)lv) ? (Mahjong.AI.AiLevel)lv : usual;

    private static VoiceStyle? Find(string? id) => id is null ? null : VoiceSettings.All.FirstOrDefault(v => v.Id == id);
}

/// <summary>
/// 管理者の合言葉を入れる欄の、見えない入口(クレジットの見出し、または対局中のドラの枠のいちばん右の牌を、すばやく 7 回タップする)。
/// 間が 1 秒より空いたら数え直す。7 回目で true を返し、また 0 から数える。
/// </summary>
public sealed class SecretTaps
{
    public const int Count = 7;
    public static readonly TimeSpan MaxGap = TimeSpan.FromSeconds(1);

    private int _taps;
    private DateTime _last = DateTime.MinValue;

    /// <summary>数えたタップを捨てる(新しい対局が始まったとき)。</summary>
    public void Reset() { _taps = 0; _last = DateTime.MinValue; }

    public bool Tap(DateTime now)
    {
        _taps = now - _last <= MaxGap ? _taps + 1 : 1;
        _last = now;
        if (_taps < Count) return false;
        _taps = 0;
        return true;
    }
}
