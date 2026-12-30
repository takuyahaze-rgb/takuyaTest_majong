using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>管理者の設定のうち、対戦相手の画面にも出す(「みんなにも」)項目。項目ごとに選ぶ。</summary>
[Flags]
public enum OwnerShare
{
    None = 0,
    /// <summary>席の近くのアイコン。</summary>
    Icon = 1,
    /// <summary>鳴き・和了の掛け声。</summary>
    Voice = 2,
    /// <summary>役の読み上げの声。</summary>
    YakuVoice = 4,
    /// <summary>吹き出しのスタンプの解放(部屋の全員が使える)。</summary>
    TextStamps = 8,
    /// <summary>キャラクタースタンプの解放(部屋の全員が使える)。</summary>
    Stamps = 16,
}

/// <summary>
/// 管理者だけが決められる、自分の席の見た目・声・スタンプ(管理者の端末に保存する)。
/// 自分の席の近くに出すアイコン、自分の鳴き・和了の掛け声、和了したときの役の読み上げの声(null は「いつもの」=URL の設定の声)、
/// 解放する吹き出しのスタンプとキャラクタースタンプ(管理者画面で使えなくしていても、使えるようにする)。
/// <see cref="Share"/> に入っている項目は、対戦相手の画面にも同じものを出す(サーバーが合言葉を確かめてから全員に送る)。
/// スタンプの解放を「みんなにも」にすると、部屋の全員がそのスタンプを使える。
/// </summary>
public sealed record OwnerStyle(string? HeroineId = null, string? Voice = null, string? YakuVoice = null,
    bool TextStamps = false, IReadOnlyList<string>? Stamps = null, OwnerShare Share = OwnerShare.None)
{
    /// <summary>何も変えない設定。</summary>
    public static readonly OwnerStyle None = new();

    /// <summary>その項目を「みんなにも」にしているか。</summary>
    public bool Shares(OwnerShare item) => (Share & item) == item;

    /// <summary>その項目の「自分だけ・みんなにも」を変えた設定。</summary>
    public OwnerStyle WithShare(OwnerShare item, bool on) => this with { Share = on ? Share | item : Share & ~item };

    /// <summary>そのキャラクタースタンプを解放しているか。</summary>
    public bool Unlocks(string stampId) => Stamps?.Contains(stampId) == true;

    /// <summary>そのキャラクタースタンプの解放を切り替えた設定(並びは Stamps.All の順)。</summary>
    public OwnerStyle ToggleStamp(string stampId)
    {
        var set = (Stamps ?? []).ToHashSet();
        if (!set.Remove(stampId)) set.Add(stampId);
        var ids = global::Mahjong.Web.Game.Stamps.KnownCharacterIds(set);
        return this with { Stamps = ids.Count > 0 ? ids : null };
    }

    /// <summary>自分の画面で使う見た目・声・スタンプ(何も選んでいなければ null)。</summary>
    public SeatStyle? Style => new SeatStyle(HeroineId, Voice, YakuVoice, TextStamps, Stamps).Normalize();

    /// <summary>サーバーに預けて、対戦相手の画面にも出すもの(「みんなにも」にした項目だけ。1 つも無ければ null)。</summary>
    public SeatStyle? Shared => new SeatStyle(
        Shares(OwnerShare.Icon) ? HeroineId : null,
        Shares(OwnerShare.Voice) ? Voice : null,
        Shares(OwnerShare.YakuVoice) ? YakuVoice : null,
        Shares(OwnerShare.TextStamps) && TextStamps,
        Shares(OwnerShare.Stamps) ? Stamps : null).Normalize();

    /// <summary>端末に保存する形(h=rena;v=standard;y=;t=1;c=rena_1,zundamon_2;s=i,v,y,t,c)。</summary>
    public string Format()
    {
        var share = new List<string>();
        foreach (var (item, code) in ShareCodes)
            if (Shares(item)) share.Add(code);
        return $"h={HeroineId};v={Voice};y={YakuVoice};t={(TextStamps ? 1 : 0)};c={string.Join(",", Stamps ?? [])};s={string.Join(",", share)}";
    }

    private static readonly (OwnerShare Item, string Code)[] ShareCodes =
    [
        (OwnerShare.Icon, "i"), (OwnerShare.Voice, "v"), (OwnerShare.YakuVoice, "y"), (OwnerShare.TextStamps, "t"), (OwnerShare.Stamps, "c"),
    ];

    /// <summary>
    /// 保存した形から読む(壊れていたら、読めた分だけ)。前の形の s=1(アイコンと声をまとめて「みんなにも」)は、アイコン・掛け声・役の声の 3 つにする。
    /// </summary>
    public static OwnerStyle Parse(string? text)
    {
        var values = (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0])
            .ToDictionary(g => g.Key, g => g.First()[1]);
        string? Get(string key) => values.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
        var stamps = global::Mahjong.Web.Game.Stamps.KnownCharacterIds((Get("c") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        var style = new SeatStyle(Get("h"), Get("v"), Get("y"), Get("t") == "1", stamps).Normalize();
        var share = OwnerShare.None;
        if (Get("s") == "1") share = OwnerShare.Icon | OwnerShare.Voice | OwnerShare.YakuVoice;
        else
        {
            var codes = (Get("s") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
            foreach (var (item, code) in ShareCodes)
                if (codes.Contains(code)) share |= item;
        }
        return new OwnerStyle(style?.HeroineId, style?.Voice, style?.YakuVoice, style?.TextStamps ?? false, style?.Stamps, share);
    }

    /// <summary>中身で比べる(スタンプの ID は並びも含めて比べる)。</summary>
    public bool Equals(OwnerStyle? other) =>
        other is not null && HeroineId == other.HeroineId && Voice == other.Voice && YakuVoice == other.YakuVoice
        && TextStamps == other.TextStamps && Share == other.Share && (Stamps ?? []).SequenceEqual(other.Stamps ?? []);

    public override int GetHashCode() => HashCode.Combine(HeroineId, Voice, YakuVoice, TextStamps, Share, string.Join(",", Stamps ?? []));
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

    /// <summary>その席が和了したときの役の読み上げの声(決めていなければ <paramref name="usual"/>)。</summary>
    public static VoiceStyle YakuVoiceOf(SeatStyle? style, VoiceStyle usual) => Find(style?.YakuVoice) ?? usual;

    /// <summary>吹き出しのスタンプを使えるか(URL で使える、または席のどれかが解放している)。</summary>
    public static bool TextStampsOn(bool byUrl, IEnumerable<SeatStyle?> seats) => byUrl || seats.Any(s => s?.TextStamps == true);

    /// <summary>使えるキャラクタースタンプ(URL で選ばれたものと、席のどれかが解放しているもの)。</summary>
    public static IReadOnlySet<string> CharacterStampsOn(IEnumerable<string> byUrl, IEnumerable<SeatStyle?> seats) =>
        byUrl.Concat(seats.SelectMany(s => s?.Stamps ?? [])).ToHashSet();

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
