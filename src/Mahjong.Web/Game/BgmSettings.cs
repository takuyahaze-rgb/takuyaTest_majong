namespace Mahjong.Web.Game;

/// <summary>対局中に流す BGM 1 曲。<paramref name="File"/> が null なら「なし」(流さない)。</summary>
/// <param name="Id">URL の設定 <c>bgm=</c> に入れる名前。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="File">曲のファイル(wwwroot からの相対パス)。曲の最後まで流れたら最初に戻って繰り返す。</param>
public sealed record BgmTrack(string Id, string Name, string? File);

/// <summary>
/// 対局中の BGM の選び方。管理者画面で選ぶと、URL の設定の <c>bgm=</c> に入る。
/// 曲を増やすときは、曲を <c>wwwroot/sounds/bgm/</c> に置いて <see cref="All"/> に 1 行足す。
/// </summary>
public static class BgmSettings
{
    /// <summary>BGM なし(指定なし・知らない値もこれ。そのときは URL に付けない)。</summary>
    public static readonly BgmTrack None = new("none", "なし", null);

    /// <summary>選べる BGM(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<BgmTrack> All =
    [
        None,
        new("kimidake", "君だけの風景", "sounds/bgm/kimidake_no_fukei.mp3"),
    ];

    /// <summary>URL の設定 <c>bgm=</c> から曲を決める。</summary>
    public static BgmTrack Parse(string? value) =>
        All.FirstOrDefault(t => string.Equals(t.Id, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? None;

    /// <summary>URL に付けなくてよい(なし)か。</summary>
    public static bool IsNone(BgmTrack track) => track.File is null;
}
