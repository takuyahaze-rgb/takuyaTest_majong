namespace Mahjong.Web.Game;

/// <summary>URL を送るときの案内文(URL 発行画面の「案内文つきでコピー」)。</summary>
public static class ShareMessage
{
    /// <summary>URL の上に付ける案内文。</summary>
    public const string Lead = "アプリのインストールもログインもいらない、無料の麻雀アプリです。\nブラウザで開くだけで遊べます。自由にご使用ください。";

    /// <summary>案内文の下に URL を付けた文章(そのまま貼り付けて送れる)。</summary>
    public static string With(string url) => $"{Lead}\n{url}";
}
