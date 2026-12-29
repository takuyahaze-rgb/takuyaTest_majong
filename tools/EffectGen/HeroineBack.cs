using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;

/// <summary>
/// ヒロインモードの牌の裏面。通常の裏面(mahjong_tiles/svg/back.svg)と同じ形・模様で色をピンクにし、真ん中にハートを置く。
/// 図形の寸法はここに一度だけ書き、SVG と PNG の両方をそこから作る(形がずれないように)。
/// 座標は SVG の 300×420 が基準。
/// </summary>
static class HeroineBack
{
    private const int W = 300, H = 420;

    // 色
    private const string FaceTop = "#f48fb1", FaceBottom = "#de5f8e";      // 表(上面)
    private const string DarkTop = "#a93a68", DarkBottom = "#7e2450";      // 側面の濃い部分
    private const string BodyTop = "#f5e6d3", BodyBottom = "#e3cdb2";      // 牌の地(下の層)
    private const string Pattern = "#ffd6e6";                              // 七宝模様の線
    private const string Gold = "#f3d27a";                                 // 内側の金の枠
    private const string Edge = "#ffb8d2";                                 // 外側のふち
    private const string HeartTop = "#ffffff", HeartBottom = "#ffc2d9";    // ハートの中
    private const string HeartLine = "#c2185b";                            // ハートの縁

    // 角丸の長方形 (x, y, 幅, 高さ, 角の半径)
    private static readonly (float X, float Y, float W, float H, float R) Body = (4, 44, 292, 372, 26);
    private static readonly (float X, float Y, float W, float H, float R) Dark = (4, 26, 292, 366, 26);
    private static readonly (float X, float Y, float W, float H, float R) Face = (4, 4, 292, 372, 26);
    private static readonly (float X, float Y, float W, float H, float R) Inner = (26, 26, 248, 328, 12);
    private static readonly (float X, float Y, float W, float H, float R) Rim = (5.5f, 5.5f, 289, 369, 24.5f);

    /// <summary>七宝模様の円の中心(通常の裏面と同じ並び)。半径 34。</summary>
    private static IEnumerable<(float X, float Y)> PatternCircles()
    {
        for (int col = 0; col <= 10; col++)
        {
            float x = -20 + col * 34;
            float y0 = col % 2 == 0 ? -14 : 20;
            for (float y = y0; y <= 400; y += 68) yield return (x, y);
        }
    }

    /// <summary>ハートの輪郭(3 次ベジェ曲線)。中心は内側の枠の中央 (150, 190) 付近。</summary>
    private static readonly PointF[] HeartCurve =
    [
        new(150, 252),
        new(150, 252), new(86, 212), new(86, 166),
        new(86, 140), new(106, 124), new(126, 124),
        new(140, 124), new(148, 132), new(150, 143),
        new(152, 132), new(160, 124), new(174, 124),
        new(194, 124), new(214, 140), new(214, 166),
        new(214, 212), new(150, 252), new(150, 252),
    ];

    // ───── SVG ─────

    public static string Svg()
    {
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{W}\" height=\"{H}\" viewBox=\"0 0 {W} {H}\">");
        sb.Append("<defs>");
        sb.Append(Gradient("s", BodyTop, BodyBottom));
        sb.Append(Gradient("d", DarkTop, DarkBottom));
        sb.Append(Gradient("k", FaceTop, FaceBottom));
        sb.Append(Gradient("h", HeartTop, HeartBottom));
        sb.Append("</defs>");
        sb.Append($"<clipPath id=\"c\">{Rect(Inner, "")}</clipPath>");
        sb.Append(Rect(Body, "fill=\"url(#s)\""));
        sb.Append(Rect(Dark, "fill=\"url(#d)\""));
        sb.Append(Rect(Face, "fill=\"url(#k)\""));
        sb.Append($"<g clip-path=\"url(#c)\" fill=\"none\" stroke=\"{Pattern}\" stroke-opacity=\".45\" stroke-width=\"2.4\">");
        foreach (var (x, y) in PatternCircles()) sb.Append($"<circle cx=\"{N(x)}\" cy=\"{N(y)}\" r=\"34\"/>");
        sb.Append("</g>");
        sb.Append(Rect(Inner, $"fill=\"none\" stroke=\"{Gold}\" stroke-width=\"3.5\""));
        sb.Append(Rect(Rim, $"fill=\"none\" stroke=\"{Edge}\" stroke-width=\"2\""));
        // ハート: 白いふち取り → 本体(グラデーション + 濃いピンクの縁)
        string d = HeartPathData();
        sb.Append($"<path d=\"{d}\" fill=\"none\" stroke=\"#ffffff\" stroke-opacity=\".85\" stroke-width=\"14\" stroke-linejoin=\"round\"/>");
        sb.Append($"<path d=\"{d}\" fill=\"url(#h)\" stroke=\"{HeartLine}\" stroke-width=\"5\" stroke-linejoin=\"round\"/>");
        // つや
        sb.Append("<ellipse cx=\"118\" cy=\"152\" rx=\"14\" ry=\"9\" fill=\"#ffffff\" opacity=\".9\" transform=\"rotate(-35 118 152)\"/>");
        sb.Append("</svg>");
        return sb.ToString();
    }

    private static string Gradient(string id, string top, string bottom) =>
        $"<linearGradient id=\"{id}\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\"><stop offset=\"0\" stop-color=\"{top}\"/><stop offset=\"1\" stop-color=\"{bottom}\"/></linearGradient>";

    private static string Rect((float X, float Y, float W, float H, float R) r, string attrs) =>
        $"<rect x=\"{N(r.X)}\" y=\"{N(r.Y)}\" width=\"{N(r.W)}\" height=\"{N(r.H)}\" rx=\"{N(r.R)}\" {attrs}/>";

    private static string HeartPathData()
    {
        var sb = new StringBuilder($"M{N(HeartCurve[0].X)} {N(HeartCurve[0].Y)}");
        for (int i = 1; i + 2 < HeartCurve.Length; i += 3)
            sb.Append($"C{P(HeartCurve[i])} {P(HeartCurve[i + 1])} {P(HeartCurve[i + 2])}");
        return sb.Append('Z').ToString();
    }

    private static string P(PointF p) => $"{N(p.X)} {N(p.Y)}";
    private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    // ───── PNG ─────

    public static Bitmap Png(int scale)
    {
        var bmp = new Bitmap(W * scale, H * scale, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);
        g.ScaleTransform(scale, scale);

        Fill(g, Body, BodyTop, BodyBottom);
        Fill(g, Dark, DarkTop, DarkBottom);
        Fill(g, Face, FaceTop, FaceBottom);

        using (var inner = RoundRect(Inner))
        {
            var saved = g.Save();
            g.SetClip(inner);
            using var pen = new Pen(Color.FromArgb((int)(255 * 0.45), Hex(Pattern)), 2.4f);
            foreach (var (x, y) in PatternCircles()) g.DrawEllipse(pen, x - 34, y - 34, 68, 68);
            g.Restore(saved);

            using var gold = new Pen(Hex(Gold), 3.5f);
            g.DrawPath(gold, inner);
        }
        using (var rim = RoundRect(Rim))
        using (var pen = new Pen(Hex(Edge), 2f))
            g.DrawPath(pen, rim);

        using (var heart = new GraphicsPath())
        {
            heart.AddBeziers(HeartCurve);
            heart.CloseFigure();
            using (var halo = new Pen(Color.FromArgb((int)(255 * 0.85), Color.White), 14) { LineJoin = LineJoin.Round })
                g.DrawPath(halo, heart);
            var b = heart.GetBounds();
            using (var fill = new LinearGradientBrush(new RectangleF(b.X, b.Y - 1, b.Width, b.Height + 2), Hex(HeartTop), Hex(HeartBottom), LinearGradientMode.Vertical))
                g.FillPath(fill, heart);
            using var line = new Pen(Hex(HeartLine), 5) { LineJoin = LineJoin.Round };
            g.DrawPath(line, heart);
        }

        // つや
        var state = g.Save();
        g.TranslateTransform(118, 152);
        g.RotateTransform(-35);
        using (var shine = new SolidBrush(Color.FromArgb((int)(255 * 0.9), Color.White)))
            g.FillEllipse(shine, -14, -9, 28, 18);
        g.Restore(state);
        return bmp;
    }

    private static void Fill(Graphics g, (float X, float Y, float W, float H, float R) r, string top, string bottom)
    {
        using var path = RoundRect(r);
        using var brush = new LinearGradientBrush(new RectangleF(r.X, r.Y - 0.5f, r.W, r.H + 1), Hex(top), Hex(bottom), LinearGradientMode.Vertical);
        g.FillPath(brush, path);
    }

    private static GraphicsPath RoundRect((float X, float Y, float W, float H, float R) r)
    {
        var p = new GraphicsPath();
        float d = r.R * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.X + r.W - d, r.Y, d, d, 270, 90);
        p.AddArc(r.X + r.W - d, r.Y + r.H - d, d, d, 0, 90);
        p.AddArc(r.X, r.Y + r.H - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static Color Hex(string hex) => ColorTranslator.FromHtml(hex);
}
