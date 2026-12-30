using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>
/// 対戦モードで管理者だけが決められる、自分の席の見た目と声(管理者の端末に保存する)。
/// 自分の席の近くに出すヒロインのアイコン、自分の鳴き・和了の掛け声、和了したときの役の読み上げの声(null は「いつもの」=URL の設定の声)。
/// <see cref="Share"/> が true なら、対戦相手の画面にも同じものを出す(サーバーが合言葉を確かめてから全員に送る)。
/// </summary>
public sealed record OwnerStyle(string? HeroineId = null, string? Voice = null, string? YakuVoice = null, bool Share = false)
{
    /// <summary>何も変えない設定。</summary>
    public static readonly OwnerStyle None = new();

    /// <summary>自分の画面で使う見た目と声(何も選んでいなければ null)。</summary>
    public SeatStyle? Style => new SeatStyle(HeroineId, Voice, YakuVoice).Normalize();

    /// <summary>サーバーに預けて、対戦相手の画面にも出す見た目と声(「自分だけ」なら null)。</summary>
    public SeatStyle? Shared => Share ? Style : null;

    /// <summary>端末に保存する形(h=rena;v=standard;y=;s=1)。</summary>
    public string Format() => $"h={HeroineId};v={Voice};y={YakuVoice};s={(Share ? 1 : 0)}";

    /// <summary>保存した形から読む(壊れていたら、読めた分だけ)。</summary>
    public static OwnerStyle Parse(string? text)
    {
        var values = (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .Where(p => p.Length == 2)
            .GroupBy(p => p[0])
            .ToDictionary(g => g.Key, g => g.First()[1]);
        string? Get(string key) => values.TryGetValue(key, out var v) && v.Length > 0 ? v : null;
        var style = new SeatStyle(Get("h"), Get("v"), Get("y")).Normalize();
        return new OwnerStyle(style?.HeroineId, style?.Voice, style?.YakuVoice, Get("s") == "1");
    }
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

    private static VoiceStyle? Find(string? id) => id is null ? null : VoiceSettings.All.FirstOrDefault(v => v.Id == id);
}

/// <summary>
/// 管理者の合言葉を入れる欄の、見えない入口(対戦の待機画面の見出しを、すばやく 7 回タップする)。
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
