using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>管理者の設定のうち、対戦相手の画面にも出す(「みんなにも」)項目。項目ごとに選ぶ。</summary>
[Flags]
public enum OwnerShare
{
    None = 0,
    /// <summary>席の近くのアイコン。</summary>
    Icon = 1,
    /// <summary>鳴き・和了の掛け声(自分の席の声を、みんなの画面でも)。</summary>
    Voice = 2,
    /// <summary>役の読み上げの声(自分の和了の声を、みんなの画面でも)。</summary>
    YakuVoice = 4,
    /// <summary>吹き出しのスタンプの解放(部屋の全員に効く)。</summary>
    TextStamps = 8,
    /// <summary>キャラクタースタンプの解放(部屋の全員に効く)。</summary>
    Stamps = 16,
    /// <summary>掛け声を全員(CPU も)の掛け声にする(<see cref="Voice"/> と一緒に入れる)。</summary>
    VoiceAll = 32,
    /// <summary>役の読み上げの声を全員の和了の声にする(<see cref="YakuVoice"/> と一緒に入れる)。</summary>
    YakuVoiceAll = 64,
}

/// <summary>掛け声・役の声の「自分だけ・みんなにも・全員の声」。</summary>
public enum VoiceShare
{
    /// <summary>自分の席の声を、自分の画面だけで。</summary>
    Mine,
    /// <summary>自分の席の声を、みんなの画面でも。</summary>
    Shared,
    /// <summary>全員(CPU も)の声を、みんなの画面で。</summary>
    All,
}

/// <summary>
/// 管理者だけが決められる、自分の席の見た目・声・スタンプ(管理者の端末に保存する)。
/// 自分の席の近くに出すアイコン、自分の鳴き・和了の掛け声、和了したときの役の読み上げの声(null は「いつもの」=URL の設定の声)、
/// 吹き出しのスタンプとキャラクタースタンプの解放(null は「いつもの」=URL の設定のまま。決めると URL の設定の代わりにそれを使う)。
/// <see cref="Share"/> に入っている項目は、対戦相手の画面にも同じものを出す(サーバーが合言葉を確かめてから全員に送る)。
/// スタンプの解放を「みんなにも」にすると、部屋の全員がそのとおりになる(使えなくすることもできる)。
/// 掛け声・役の声は「全員の声」にすると、全員(CPU も)の声がその声になる。
/// </summary>
public sealed record OwnerStyle(string? HeroineId = null, string? Voice = null, string? YakuVoice = null,
    bool? TextStamps = null, IReadOnlyList<string>? Stamps = null, OwnerShare Share = OwnerShare.None)
{
    /// <summary>何も変えない設定。</summary>
    public static readonly OwnerStyle None = new();

    /// <summary>その項目を「みんなにも」にしているか。</summary>
    public bool Shares(OwnerShare item) => (Share & item) == item;

    /// <summary>その項目の「自分だけ・みんなにも」を変えた設定。</summary>
    public OwnerStyle WithShare(OwnerShare item, bool on) => this with { Share = on ? Share | item : Share & ~item };

    /// <summary>掛け声(<see cref="OwnerShare.Voice"/>)・役の声(<see cref="OwnerShare.YakuVoice"/>)の「自分だけ・みんなにも・全員の声」。</summary>
    public VoiceShare VoiceShareOf(OwnerShare item) =>
        !Shares(item) ? VoiceShare.Mine : Shares(AllOf(item)) ? VoiceShare.All : VoiceShare.Shared;

    /// <summary>掛け声・役の声の「自分だけ・みんなにも・全員の声」を変えた設定。</summary>
    public OwnerStyle WithVoiceShare(OwnerShare item, VoiceShare share) =>
        WithShare(item, share != VoiceShare.Mine).WithShare(AllOf(item), share == VoiceShare.All);

    private static OwnerShare AllOf(OwnerShare item) => item == OwnerShare.YakuVoice ? OwnerShare.YakuVoiceAll : OwnerShare.VoiceAll;

    /// <summary>そのキャラクタースタンプを使えるようにしているか(いつものときは <paramref name="usual"/> = URL の設定で使えるもの)。</summary>
    public bool Unlocks(string stampId, IEnumerable<string>? usual = null) => (Stamps ?? usual ?? [])?.Contains(stampId) == true;

    /// <summary>
    /// そのキャラクタースタンプを使えるか使えないかを切り替えた設定(並びは Stamps.All の順)。
    /// いつものときは、<paramref name="usual"/>(URL の設定で使えるもの)から切り替える。全部外すと「1 つも使えない」になる。
    /// </summary>
    public OwnerStyle ToggleStamp(string stampId, IEnumerable<string>? usual = null)
    {
        var set = (Stamps ?? usual ?? []).ToHashSet();
        if (!set.Remove(stampId)) set.Add(stampId);
        return this with { Stamps = global::Mahjong.Web.Game.Stamps.KnownCharacterIds(set) };
    }

    /// <summary>自分の画面で使う見た目・声・スタンプ(何も選んでいなければ null)。</summary>
    public SeatStyle? Style => new SeatStyle(HeroineId, Voice, YakuVoice, TextStamps, Stamps,
        Shares(OwnerShare.Voice | OwnerShare.VoiceAll), Shares(OwnerShare.YakuVoice | OwnerShare.YakuVoiceAll)).Normalize();

    /// <summary>
    /// 通常・ヒロインモードで使う見た目・声・スタンプ。そのモードには「全員の声」を選ぶボタンが無いので、
    /// 対戦で選んだ「全員の声」は使わない(CPU の声は変えない)。
    /// </summary>
    public SeatStyle? LocalStyle => Style is { } s ? s with { VoiceForAll = false, YakuVoiceForAll = false } : null;

    /// <summary>サーバーに預けて、対戦相手の画面にも出すもの(「みんなにも」にした項目だけ。1 つも無ければ null)。</summary>
    public SeatStyle? Shared => new SeatStyle(
        Shares(OwnerShare.Icon) ? HeroineId : null,
        Shares(OwnerShare.Voice) ? Voice : null,
        Shares(OwnerShare.YakuVoice) ? YakuVoice : null,
        Shares(OwnerShare.TextStamps) ? TextStamps : null,
        Shares(OwnerShare.Stamps) ? Stamps : null,
        Shares(OwnerShare.Voice | OwnerShare.VoiceAll),
        Shares(OwnerShare.YakuVoice | OwnerShare.YakuVoiceAll)).Normalize();

    /// <summary>
    /// 端末に保存する形(h=rena;v=standard;y=;t=on;c=rena_1,zundamon_2;s=i,v,y,t,c,va,ya)。
    /// t= は on(解放する)・off(使えなくする)・空(いつもの)。c= は空がいつもの、- が 1 つも使えない。
    /// </summary>
    public string Format()
    {
        var share = new List<string>();
        foreach (var (item, code) in ShareCodes)
            if (Shares(item)) share.Add(code);
        string stamps = Stamps is null ? "" : Stamps.Count == 0 ? NoStamps : string.Join(",", Stamps);
        return $"h={HeroineId};v={Voice};y={YakuVoice};t={TextStamps switch { true => "on", false => "off", null => "" }};c={stamps};s={string.Join(",", share)}";
    }

    private const string NoStamps = "-";

    private static readonly (OwnerShare Item, string Code)[] ShareCodes =
    [
        (OwnerShare.Icon, "i"), (OwnerShare.Voice, "v"), (OwnerShare.YakuVoice, "y"), (OwnerShare.TextStamps, "t"), (OwnerShare.Stamps, "c"),
        (OwnerShare.VoiceAll, "va"), (OwnerShare.YakuVoiceAll, "ya"),
    ];

    /// <summary>
    /// 保存した形から読む(壊れていたら、読めた分だけ)。前の形の s=1(アイコンと声をまとめて「みんなにも」)は、アイコン・掛け声・役の声の 3 つにする。
    /// 前の形の t=1 は「解放する」、t=0 と空の c= は「いつもの」(前は解放を足すだけで、使えなくすることはできなかったため)。
    /// </summary>
    public static OwnerStyle Parse(string? text)
    {
        var values = (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0])
            .ToDictionary(g => g.Key, g => g.First()[1]);
        string? Get(string key) => values.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
        bool? textStamps = Get("t") switch { "1" or "on" => true, "off" => false, _ => null };
        IReadOnlyList<string>? stamps = Get("c") switch
        {
            null => null,
            NoStamps => [],
            var c => global::Mahjong.Web.Game.Stamps.KnownCharacterIds(c.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)),
        };
        if (stamps is { Count: 0 } && Get("c") != NoStamps) stamps = null;   // 知らないスタンプだけだったときは、いつもの
        var style = new SeatStyle(Get("h"), Get("v"), Get("y"), textStamps, stamps).Normalize();
        var share = OwnerShare.None;
        if (Get("s") == "1") share = OwnerShare.Icon | OwnerShare.Voice | OwnerShare.YakuVoice;
        else
        {
            var codes = (Get("s") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var (item, code) in ShareCodes)
                if (codes.Contains(code)) share |= item;
        }
        return new OwnerStyle(style?.HeroineId, style?.Voice, style?.YakuVoice, style?.TextStamps, style?.Stamps, share);
    }

    /// <summary>中身で比べる(スタンプの ID は並びも含めて比べる。null(いつもの)と空は別)。</summary>
    public bool Equals(OwnerStyle? other) =>
        other is not null && HeroineId == other.HeroineId && Voice == other.Voice && YakuVoice == other.YakuVoice
        && TextStamps == other.TextStamps && Share == other.Share
        && (Stamps is null) == (other.Stamps is null) && (Stamps ?? []).SequenceEqual(other.Stamps ?? []);

    public override int GetHashCode() => HashCode.Combine(HeroineId, Voice, YakuVoice, TextStamps, Share, Stamps is null ? null : string.Join(",", Stamps));
}

/// <summary>対戦の画面で、席ごとの見た目と声を決める(管理者が決めたもの。無ければ「いつもの」)。</summary>
public static class OwnerStyles
{
    /// <summary>
    /// その席(席 0 が自分)の見た目と声。自分が管理者なら、自分の席は「自分だけ」でも自分の画面では使う。
    /// ほかの席は、サーバーから届いたもの(管理者が「みんなにも」を選んだ席だけ)。
    /// </summary>
    public static SeatStyle? Of(int seat, IReadOnlyList<SeatStyle?> shared, bool isOwner, OwnerStyle own) =>
        seat == 0 && isOwner ? own.Style : seat >= 0 && seat < shared.Count ? shared[seat] : null;

    /// <summary>その席の鳴き・和了の掛け声の声(決めていなければ <paramref name="usual"/>)。</summary>
    public static VoiceStyle VoiceOf(SeatStyle? style, VoiceStyle usual) => Find(style?.Voice) ?? usual;

    /// <summary>
    /// その席の鳴き・和了の掛け声の声。その席が決めた声、無ければ「全員の声」にした席の声、無ければ <paramref name="usual"/>。
    /// </summary>
    public static VoiceStyle VoiceOf(SeatStyle? style, IEnumerable<SeatStyle?> seats, VoiceStyle usual) =>
        Find(style?.Voice) ?? Find(seats.FirstOrDefault(s => s?.VoiceForAll == true)?.Voice) ?? usual;

    /// <summary>その席が和了したときの役の読み上げの声(決めていなければ <paramref name="usual"/>)。</summary>
    public static VoiceStyle YakuVoiceOf(SeatStyle? style, VoiceStyle usual) => Find(style?.YakuVoice) ?? usual;

    /// <summary>その席が和了したときの役の読み上げの声。その席が決めた声、無ければ「全員の声」にした席の声、無ければ <paramref name="usual"/>。</summary>
    public static VoiceStyle YakuVoiceOf(SeatStyle? style, IEnumerable<SeatStyle?> seats, VoiceStyle usual) =>
        Find(style?.YakuVoice) ?? Find(seats.FirstOrDefault(s => s?.YakuVoiceForAll == true)?.YakuVoice) ?? usual;

    /// <summary>吹き出しのスタンプを使えるか(席のどれか(自分の席が先)が決めていればそれ、無ければ URL の設定)。</summary>
    public static bool TextStampsOn(bool byUrl, IEnumerable<SeatStyle?> seats) =>
        seats.Select(s => s?.TextStamps).FirstOrDefault(t => t is not null) ?? byUrl;

    /// <summary>使えるキャラクタースタンプ(席のどれか(自分の席が先)が決めていればそれ、無ければ URL の設定で選ばれたもの)。</summary>
    public static IReadOnlySet<string> CharacterStampsOn(IEnumerable<string> byUrl, IEnumerable<SeatStyle?> seats) =>
        (seats.Select(s => s?.Stamps).FirstOrDefault(s => s is not null) ?? byUrl).ToHashSet();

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

    public bool Tap(DateTime now)
    {
        _taps = now - _last <= MaxGap ? _taps + 1 : 1;
        _last = now;
        if (_taps < Count) return false;
        _taps = 0;
        return true;
    }
}
