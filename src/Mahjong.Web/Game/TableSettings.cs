namespace Mahjong.Web.Game;

/// <summary>雀卓の見た目 1 種類。</summary>
/// <param name="Id">URL の table= に書く値。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="Image">卓の画像(wwwroot からの相対パス)。tools/EffectGen・tools/ImagePrep で作る。</param>
public sealed record TableStyle(string Id, string Name, string Image);

/// <summary>
/// 雀卓の画像。管理者画面でモードごとに選び、遊ぶ URL の ?table=… に入れる。
/// 指定が無い・知らない値なら夕暮れのデッキ。
/// </summary>
public static class TableSettings
{
    /// <summary>選べる雀卓(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<TableStyle> All =
    [
        new("green", "緑の羅紗", "images/tables/green.jpg"),
        new("blue", "紺の羅紗", "images/tables/blue.jpg"),
        new("wine", "ワインレッド", "images/tables/wine.jpg"),
        new("pink", "さくら色", "images/tables/pink.jpg"),
        new("black", "漆黒", "images/tables/black.jpg"),
        new("sunset", "夕暮れのデッキ", "images/tables/sunset.jpg"),
    ];

    /// <summary>
    /// URL で指定がないときの卓。オリジナルの絵から作った「夕暮れのデッキ」を既定にする
    /// (緑の羅紗などにしたい URL には table=green などを付ける)。
    /// </summary>
    public static TableStyle Default => All.First(t => t.Id == "sunset");

    /// <summary>URL の table= の値から卓を決める。</summary>
    public static TableStyle Parse(string? value) =>
        All.FirstOrDefault(t => string.Equals(t.Id, value, StringComparison.OrdinalIgnoreCase)) ?? Default;

    public static bool IsDefault(TableStyle table) => table.Id == Default.Id;
}
