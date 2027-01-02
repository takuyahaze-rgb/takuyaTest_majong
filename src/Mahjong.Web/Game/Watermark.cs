using System.Globalization;
using System.Text;

namespace Mahjong.Web.Game;

/// <summary>
/// 画面の透かし(管理者以外の人)。スクリーンショット・録画はウェブページからは止められないので、
/// 撮られて広まったときに、どの URL(を送った人)の画面か分かるよう、URL の ID・名前・日時を薄く斜めに並べて画面の全体に重ねる。
/// 1 枚分の絵(SVG)を作り、CSS の背景として繰り返して敷き詰める。
/// </summary>
public static class Watermark
{
    /// <summary>絵 1 枚分の大きさ(px)。これを縦横に繰り返す。</summary>
    public const int TileWidth = 340, TileHeight = 190;

    /// <summary>透かしに書く 2 行(1 行目: URL の ID と名前、2 行目: 日時と「無断転載禁止」)。</summary>
    public static (string First, string Second) Lines(string? linkId, string? name, DateTime now)
    {
        var first = new List<string> { string.IsNullOrWhiteSpace(linkId) ? "ID なし" : $"ID {linkId.Trim()}" };
        if (!string.IsNullOrWhiteSpace(name)) first.Add(name.Trim());
        return (string.Join(" ・ ", first), $"{now.ToString("yyyy/MM/dd HH:mm", CultureInfo.InvariantCulture)} ・ 無断転載禁止");
    }

    /// <summary>透かし 1 枚分の SVG(文字を斜めに 2 行。白い字に薄い黒の縁取りで、明るい所でも暗い所でも読める)。</summary>
    public static string Svg(string? linkId, string? name, DateTime now)
    {
        var (first, second) = Lines(linkId, name, now);
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{TileWidth}\" height=\"{TileHeight}\">");
        sb.Append(CultureInfo.InvariantCulture, $"<g transform=\"rotate(-22 {TileWidth / 2} {TileHeight / 2})\" font-family=\"sans-serif\" font-size=\"15\" font-weight=\"bold\" text-anchor=\"middle\" fill=\"#ffffff\" fill-opacity=\"0.22\" stroke=\"#000000\" stroke-opacity=\"0.16\" stroke-width=\"0.8\">");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{TileWidth / 2}\" y=\"{TileHeight / 2 - 4}\">{Escape(first)}</text>");
        sb.Append(CultureInfo.InvariantCulture, $"<text x=\"{TileWidth / 2}\" y=\"{TileHeight / 2 + 16}\" font-size=\"12\">{Escape(second)}</text>");
        sb.Append("</g></svg>");
        return sb.ToString();
    }

    /// <summary>CSS の background-image に入れる値(url("data:image/svg+xml,…"))。</summary>
    public static string CssBackground(string? linkId, string? name, DateTime now) =>
        $"url(\"data:image/svg+xml,{Uri.EscapeDataString(Svg(linkId, name, now))}\")";

    private static string Escape(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
