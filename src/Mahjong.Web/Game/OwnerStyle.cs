using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>管理者の設定の項目ごとの効かせ方。</summary>
public enum OwnerScope
{
    /// <summary>初期設定(管理者画面で決めた URL の設定のまま)。</summary>
    Default,
    /// <summary>みんなにも(部屋の全員の端末で使える・聞こえる)。</summary>
    Everyone,
    /// <summary>自分のみ(管理者の端末だけで使える・聞こえる。ほかの人は、URL の設定で使えても使えない)。</summary>
    OnlyMe,
}

/// <summary>管理者の設定の、オートのボタンの出し方(部屋の全員が同じ。自分だけに効かせることはしない)。</summary>
public enum OwnerAuto
{
    /// <summary>初期設定(いつもどおりボタンを出し、強さは URL の設定)。</summary>
    Default,
    /// <summary>みんなに出す(強さは管理者が選んだもの)。オートを始めさせはしない。</summary>
    Show,
    /// <summary>無くす(オート中の人もやめさせてから、ボタンを消す)。</summary>
    Hide,
}

/// <summary>
/// 合言葉を入れた管理者だけが決められる設定(管理者の端末に保存する)。項目ごとに「初期設定・みんなにも・自分のみ」を選ぶ。
/// - アイコン・キャラクタースタンプ: 選べる(使える)ものをタップで選ぶ。「みんなにも」なら部屋の全員がそれを使え、「自分のみ」なら管理者だけが使える。
/// - 掛け声・役の声: 管理者の鳴き・和了の声。「みんなにも」ならほかの人の端末でもその声、「自分のみ」なら管理者の端末だけ。
/// - 吹き出しのスタンプ: 「みんなにも」なら全員が使え、「自分のみ」なら管理者だけが使える。
/// 「自分のみ」でも、管理者が出したスタンプ・選んだアイコンはみんなの画面に出る。
/// </summary>
/// <param name="Voice">掛け声の声の ID(初期設定に戻しても覚えておく)。</param>
/// <param name="YakuVoice">役の読み上げの声の ID。</param>
/// <param name="Stamps">使えるキャラクタースタンプの ID(null は、まだ選んでいない=URL の設定で使えるもの)。</param>
/// <param name="Icons">選べるアイコンの ID(null は、まだ選んでいない=URL の設定で選べるもの)。</param>
public sealed record OwnerStyle(
    OwnerScope VoiceScope = OwnerScope.Default, string? Voice = null,
    OwnerScope YakuVoiceScope = OwnerScope.Default, string? YakuVoice = null,
    OwnerScope TextStampScope = OwnerScope.Default,
    OwnerScope StampScope = OwnerScope.Default, IReadOnlyList<string>? Stamps = null,
    OwnerScope IconScope = OwnerScope.Default, IReadOnlyList<string>? Icons = null,
    OwnerAuto Auto = OwnerAuto.Default, Mahjong.AI.AiLevel? AutoLevel = null)
{
    /// <summary>何も変えない設定。</summary>
    public static readonly OwnerStyle None = new();

    /// <summary>掛け声の効かせ方を変えた設定(声をまだ選んでいなければ <paramref name="usual"/>(URL の設定の声)を選んでおく)。</summary>
    public OwnerStyle WithVoiceScope(OwnerScope scope, string usual) => this with { VoiceScope = scope, Voice = Voice ?? usual };

    /// <summary>役の声の効かせ方を変えた設定(声をまだ選んでいなければ <paramref name="usual"/> を選んでおく)。</summary>
    public OwnerStyle WithYakuVoiceScope(OwnerScope scope, string usual) => this with { YakuVoiceScope = scope, YakuVoice = YakuVoice ?? usual };

    /// <summary>キャラクタースタンプの効かせ方を変えた設定(まだ選んでいなければ <paramref name="usual"/>(URL の設定で使えるもの)を選んでおく)。</summary>
    public OwnerStyle WithStampScope(OwnerScope scope, IEnumerable<string>? usual) =>
        this with { StampScope = scope, Stamps = Stamps ?? global::Mahjong.Web.Game.Stamps.KnownCharacterIds(usual) };

    /// <summary>アイコンの効かせ方を変えた設定(まだ選んでいなければ <paramref name="usual"/>(URL の設定で選べるもの)を選んでおく)。</summary>
    public OwnerStyle WithIconScope(OwnerScope scope, IEnumerable<string>? usual) =>
        this with { IconScope = scope, Icons = Icons ?? OwnerIcons.KnownIds(usual) };

    /// <summary>オートのボタンの出し方を変えた設定(強さをまだ選んでいなければ <paramref name="usual"/>(URL の設定の強さ)を選んでおく)。</summary>
    public OwnerStyle WithAuto(OwnerAuto auto, Mahjong.AI.AiLevel usual) => this with { Auto = auto, AutoLevel = AutoLevel ?? usual };

    /// <summary>オートを出すとき、全員に送る強さ(出さない・初期設定のときは null)。</summary>
    private int? SharedAutoLevel => Auto == OwnerAuto.Show && AutoLevel is { } lv ? (int)lv : null;

    /// <summary>オートのボタンを出すか(初期設定は null)。</summary>
    private bool? SharedAuto => Auto switch { OwnerAuto.Show => true, OwnerAuto.Hide => false, _ => null };

    /// <summary>そのキャラクタースタンプを選んでいるか(まだ選んでいなければ <paramref name="usual"/> = URL の設定で使えるもの)。</summary>
    public bool Unlocks(string stampId, IEnumerable<string>? usual = null) => (Stamps ?? usual ?? []).Contains(stampId);

    /// <summary>そのキャラクタースタンプを選ぶ・外す(並びは Stamps.All の順。全部外すと「1 つも使えない」)。</summary>
    public OwnerStyle ToggleStamp(string stampId, IEnumerable<string>? usual = null) =>
        this with { Stamps = global::Mahjong.Web.Game.Stamps.KnownCharacterIds(Toggle(Stamps ?? usual, stampId)) };

    /// <summary>そのアイコンを選んでいるか(まだ選んでいなければ <paramref name="usual"/> = URL の設定で選べるもの)。</summary>
    public bool HasIcon(string iconId, IEnumerable<string>? usual = null) => (Icons ?? usual ?? []).Contains(iconId);

    /// <summary>そのアイコンを選ぶ・外す(並びは OwnerIcons.All の順。全部外すと「1 つも選べない」)。</summary>
    public OwnerStyle ToggleIcon(string iconId, IEnumerable<string>? usual = null) =>
        this with { Icons = OwnerIcons.KnownIds(Toggle(Icons ?? usual, iconId)) };

    private static HashSet<string> Toggle(IEnumerable<string>? ids, string id)
    {
        var set = (ids ?? []).ToHashSet();
        if (!set.Remove(id)) set.Add(id);
        return set;
    }

    /// <summary>管理者の端末で使うもの(初期設定でない項目は、「自分のみ」でも管理者は使える)。何も決めていなければ null。</summary>
    public SeatStyle? Style => new SeatStyle(
        VoiceScope != OwnerScope.Default ? Voice : null,
        YakuVoiceScope != OwnerScope.Default ? YakuVoice : null,
        TextStampScope != OwnerScope.Default ? true : null,
        StampScope != OwnerScope.Default ? Stamps ?? [] : null,
        IconScope != OwnerScope.Default ? Icons ?? [] : null,
        SharedAuto, SharedAutoLevel).Normalize();

    /// <summary>
    /// サーバーに預けて、ほかの人の端末に効かせるもの。声は「みんなにも」のときだけ。スタンプ・アイコンは「みんなにも」なら選んだもの、
    /// 「自分のみ」なら「使えない」(空・false)。何も無ければ null。
    /// </summary>
    public SeatStyle? Shared => new SeatStyle(
        VoiceScope == OwnerScope.Everyone ? Voice : null,
        YakuVoiceScope == OwnerScope.Everyone ? YakuVoice : null,
        TextStampScope switch { OwnerScope.Everyone => true, OwnerScope.OnlyMe => false, _ => null },
        StampScope switch { OwnerScope.Everyone => Stamps ?? [], OwnerScope.OnlyMe => [], _ => null },
        IconScope switch { OwnerScope.Everyone => Icons ?? [], OwnerScope.OnlyMe => [], _ => null },
        SharedAuto, SharedAutoLevel).Normalize();

    /// <summary>
    /// 端末に保存する形(vs=e;v=zundamon;ys=;y=;ts=m;cs=e;c=zundamon_1;is=m;i=rena;as=s;al=5)。
    /// 効かせ方は 空(初期設定)・e(みんなにも)・m(自分のみ)。c= と i= は空がまだ選んでいない、- が 1 つも選ばない。as= はオートで 空(初期設定)・s(みんなに出す)・h(無くす)、al= はオートの強さ(Lv1〜5)。
    /// </summary>
    public string Format() =>
        $"vs={Code(VoiceScope)};v={Voice};ys={Code(YakuVoiceScope)};y={YakuVoice};ts={Code(TextStampScope)};" +
        $"cs={Code(StampScope)};c={Ids(Stamps)};is={Code(IconScope)};i={Ids(Icons)};" +
        $"as={Auto switch { OwnerAuto.Show => "s", OwnerAuto.Hide => "h", _ => "" }};al={(AutoLevel is { } lv ? ((int)lv).ToString() : "")}";

    private const string NoIds = "-";

    private static string Ids(IReadOnlyList<string>? ids) => ids is null ? "" : ids.Count == 0 ? NoIds : string.Join(",", ids);

    private static string Code(OwnerScope scope) => scope switch { OwnerScope.Everyone => "e", OwnerScope.OnlyMe => "m", _ => "" };

    private static OwnerScope ScopeOf(string? code) => code switch { "e" => OwnerScope.Everyone, "m" => OwnerScope.OnlyMe, _ => OwnerScope.Default };

    /// <summary>
    /// 保存した形から読む(壊れていたら、読めた分だけ)。前の形(h=;v=;y=;t=;c=;s=i,v,y,t,c)は、選んでいた声・スタンプを
    /// 「みんなにも」(s= に入っていた項目)か「自分のみ」として読む(前の「しない」(t=off)と、前のアイコン h= は初期設定に戻す)。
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
        var stamps = List("c", ids => global::Mahjong.Web.Game.Stamps.KnownCharacterIds(ids));
        string? voice = Id("v"), yakuVoice = Id("y");

        if (!values.ContainsKey("vs") && values.ContainsKey("s"))
        {
            // 前の形: s= に入っている項目は「みんなにも」、入っていなくても選んでいたものは「自分のみ」
            var codes = (Get("s") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            if (Get("s") == "1") codes = ["v", "y"];
            OwnerScope Old(string code, bool chosen) => !chosen ? OwnerScope.Default : codes.Contains(code) ? OwnerScope.Everyone : OwnerScope.OnlyMe;
            return new OwnerStyle(
                Old("v", voice is not null), voice,
                Old("y", yakuVoice is not null), yakuVoice,
                Old("t", Get("t") is "1" or "on"),
                Old("c", stamps is not null), stamps);
        }
        return new OwnerStyle(
            ScopeOf(Get("vs")), voice,
            ScopeOf(Get("ys")), yakuVoice,
            ScopeOf(Get("ts")),
            ScopeOf(Get("cs")), stamps,
            ScopeOf(Get("is")), List("i", OwnerIcons.KnownIds),
            Get("as") switch { "s" => OwnerAuto.Show, "h" => OwnerAuto.Hide, _ => OwnerAuto.Default },
            int.TryParse(Get("al"), out int al) && CpuSettings.Levels.Contains((Mahjong.AI.AiLevel)al) ? (Mahjong.AI.AiLevel)al : null);
    }

    /// <summary>中身で比べる(スタンプ・アイコンの ID は並びも含めて比べる。null(まだ選んでいない)と空は別)。</summary>
    public bool Equals(OwnerStyle? other) =>
        other is not null && VoiceScope == other.VoiceScope && Voice == other.Voice && YakuVoiceScope == other.YakuVoiceScope
        && YakuVoice == other.YakuVoice && TextStampScope == other.TextStampScope && StampScope == other.StampScope && IconScope == other.IconScope
        && SameIds(Stamps, other.Stamps) && SameIds(Icons, other.Icons);

    private static bool SameIds(IReadOnlyList<string>? a, IReadOnlyList<string>? b) => (a is null) == (b is null) && (a ?? []).SequenceEqual(b ?? []);

    public override int GetHashCode() => HashCode.Combine(VoiceScope, Voice, YakuVoiceScope, YakuVoice, TextStampScope, StampScope, IconScope,
        HashCode.Combine(Ids(Stamps), Ids(Icons)));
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
