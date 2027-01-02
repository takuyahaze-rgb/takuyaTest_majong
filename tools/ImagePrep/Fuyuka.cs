using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

/// <summary>
/// 水無瀬 冬華(ID mitsuki)の絵。HerionImage/HuyukaMinase の 6 コマの絵 4 枚を切り分け、告白の場面の挿絵・特別な画像・スタンプを作る。
/// 使い方(麻雀フォルダで): dotnet run --project tools/ImagePrep -- --fuyuka
/// </summary>
static class Fuyuka
{
    /// <summary>
    /// 切り分ける絵(ファイル名, 横のコマ数, 縦のコマ数, 最初の番号)。コマは左上から右へ、上から下への順に番号を付ける。
    /// 番号 1・2 は前からある絵(HerionImage/Nichijou の split_mitsuki_1・2)なので、3 から付ける。
    /// </summary>
    public static readonly (string File, int Cols, int Rows, int First)[] Sheets =
    [
        ("銀髪少女の桜色告白譚.png", 2, 3, 3),          // 3〜8: 特別な画像
        ("水無瀬冬華、六つの恋模様.png", 2, 3, 9),       // 9〜14: 特別な画像
        ("銀髪少女の冬景色ロマンス六景.png", 3, 2, 15),  // 15〜20: 特別な画像
        ("e9ebb3f1-69c6-4236-b6b1-ced12efddfd4.png", 3, 2, 21),   // 21〜26: 告白の場面の挿絵(雀荘とノートの 6 コマ)と特別な画像
    ];

    /// <summary>告白の場面の挿絵に使う番号(雀荘とノートの 6 コマ)。</summary>
    public const int ConfessionFirst = 21, ConfessionLast = 26;

    /// <summary>告白の場面の挿絵の幅。コマが縦長で小さい(幅 411 ほど)ので、PC でも小さく見えないように広げる。</summary>
    const int ConfessionWidth = 560;

    /// <summary>切り分けたコマのファイル。番号のあとに場面の説明を付けたもの(split_mitsuki_21_雀荘で頬づえをつく.png)があれば、それを使う。</summary>
    static string SplitPath(string dir, int n) =>
        Directory.GetFiles(dir, $"split_mitsuki_{n}_*.png").FirstOrDefault() ?? Path.Combine(dir, $"split_mitsuki_{n}.png");

    /// <summary>
    /// スタンプ(stamp/Mitsuki/スタンプの文言.txt の 4 つ)。文言は 2 行で、[ ] で囲んだ言葉をピンクにする。
    /// Piece は使うコマの番号、Crop はそのコマの中で使う所(コマの幅・高さを 1 とした左・上・幅。高さは幅から決める)。
    /// </summary>
    static readonly (string Line1, string Line2, int Piece, float X, float Y, float W)[] StampDefs =
    [
        ("受けて", "[立つわ]！", 21, 0.10f, 0.00f, 0.90f),   // 雀卓で頬づえをついて、余裕の顔
        ("……やる", "[じゃない]。", 17, 0.00f, 0.00f, 1.00f), // 横目で見ながら、少しだけ口元をゆるめる
        ("勘違い", "[しないで]。", 24, 0.00f, 0.24f, 1.00f),  // ノートで顔を半分隠して、頬を赤くする
        ("次は、", "[負けない]わよ。", 25, 0.00f, 0.08f, 1.00f), // 悔しそうに、まっすぐこちらを見る
    ];

    public static void Run(string root, string dst)
    {
        string dir = Path.Combine(root, "HerionImage", "HuyukaMinase");
        string assetDir = Path.Combine(root, "mahjong_mitsuki_route", "images");
        Directory.CreateDirectory(assetDir);
        foreach (var (file, cols, rows, first) in Sheets)
        {
            using var sheet = new Bitmap(Path.Combine(dir, file));
            var rects = SplitRects(sheet, cols, rows);
            for (int i = 0; i < rects.Count; i++)
            {
                int n = first + i;
                using var part = sheet.Clone(rects[i], PixelFormat.Format32bppArgb);
                string split = SplitPath(dir, n);
                part.Save(split, ImageFormat.Png);
                Console.WriteLine($"{split} {rects[i].Width}×{rects[i].Height} (x={rects[i].X}, y={rects[i].Y})");
                var kinds = n is >= ConfessionFirst and <= ConfessionLast ? new[] { "confession", "specials" } : new[] { "specials" };
                foreach (string kind in kinds) SaveJpeg(Resize(part, kind == "confession" ? ConfessionWidth : Math.Min(700, part.Width)), Path.Combine(dst, kind, $"mitsuki_{n}.jpg"));
                SaveJpeg(Resize(part, Math.Min(700, part.Width)), Path.Combine(assetDir, $"mitsuki_{n}.jpg"));
            }
        }
        MakeStamps(root, dir);
    }

    /// <summary>
    /// 6 コマの絵のコマの場所を求める。コマの間の白い線(ほとんど白い画素が並ぶ列・行)を、コマの境目のあたりで探し、
    /// 線の両側のコマを線に掛からないように切る。コマごとに線の位置が少し違うことがあるので、横の線は全体で、縦の線は段ごとに探す。
    /// 最後に、コマの縁に残った白っぽい列・行を削り、にじみが残らないよう 2px 内側にする。
    /// </summary>
    internal static List<Rectangle> SplitRects(Bitmap img, int cols, int rows)
    {
        var data = Pixels(img);
        int w = img.Width, h = img.Height;
        bool White(int x, int y) { int i = (y * w + x) * 4; return data[i] > 225 && data[i + 1] > 225 && data[i + 2] > 225; }
        double ColWhite(int x, int y0, int y1) { int c = 0, n = 0; for (int y = y0; y < y1; y += 2) { n++; if (White(x, y)) c++; } return (double)c / n; }
        double RowWhite(int y, int x0, int x1) { int c = 0, n = 0; for (int x = x0; x < x1; x += 2) { n++; if (White(x, y)) c++; } return (double)c / n; }

        // 境目のあたり(±6%)で白い線の範囲 [start, end) を探す
        (int Start, int End) Band(int expect, int limit, Func<int, double> whiteness)
        {
            int range = limit * 6 / 100, best = expect;
            double bestV = -1;
            for (int p = Math.Max(1, expect - range); p < Math.Min(limit - 1, expect + range); p++)
                if (whiteness(p) > bestV) { bestV = whiteness(p); best = p; }
            if (bestV < 0.8) throw new InvalidOperationException($"白い線が見つかりません(境目 {expect} のあたり)。");
            int s = best, e = best + 1;
            while (s > 0 && whiteness(s - 1) > 0.8) s--;
            while (e < limit && whiteness(e) > 0.8) e++;
            return (s, e);
        }

        var rowCuts = new List<(int Top, int Bottom)>();
        int top = 0;
        for (int r = 1; r < rows; r++)
        {
            var (s, e) = Band(h * r / rows, h, y => RowWhite(y, 0, w));
            rowCuts.Add((top, s));
            top = e;
        }
        rowCuts.Add((top, h));

        var result = new List<Rectangle>();
        foreach (var (t, b) in rowCuts)
        {
            int left = 0;
            var colCuts = new List<(int L, int R)>();
            for (int c = 1; c < cols; c++)
            {
                var (s, e) = Band(w * c / cols, w, x => ColWhite(x, t, b));
                colCuts.Add((left, s));
                left = e;
            }
            colCuts.Add((left, w));
            foreach (var (l, rgt) in colCuts)
            {
                // 縁の白い線の残り(ほとんど白い列・行)だけを削る。絵の中の明るい所まで削らないよう、各辺 8px まで
                int x0 = l, x1 = rgt, y0 = t, y1 = b;
                for (int k = 0; k < 8 && ColWhite(x0, y0, y1) > 0.85; k++) x0++;
                for (int k = 0; k < 8 && ColWhite(x1 - 1, y0, y1) > 0.85; k++) x1--;
                for (int k = 0; k < 8 && RowWhite(y0, x0, x1) > 0.85; k++) y0++;
                for (int k = 0; k < 8 && RowWhite(y1 - 1, x0, x1) > 0.85; k++) y1--;
                result.Add(Rectangle.FromLTRB(x0 + 2, y0 + 2, x1 - 2, y1 - 2));
            }
        }
        return result;
    }

    /// <summary>
    /// キャラクタースタンプを作る(stamp/Hiyori の 4 枚と同じ形)。コマの絵を角の丸い四角に切り抜いて下に置き、上に 2 行の太い文字。
    /// 全体に白いフチ(と薄い灰色の外側の線)、右上に星の飾り。背景は透過。
    /// stamp/Mitsuki/mitsuki_stamp_{番号}.png(370×320。ゲームで使う)と _large.png(740×640)、同じものを HerionImage/Stamp/ にも置く。
    /// </summary>
    static void MakeStamps(string root, string dir)
    {
        string outDir = Path.Combine(root, "stamp", "Mitsuki");
        string copyDir = Path.Combine(root, "HerionImage", "Stamp");
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(copyDir);
        var dark = Color.FromArgb(0x3a, 0x4f, 0x96);   // 冬華の色(シルバー・ブルー)の濃いもの
        var pink = Color.FromArgb(0xe8, 0x4a, 0x8a);
        for (int k = 0; k < StampDefs.Length; k++)
        {
            var (line1, line2, piece, cx, cy, cw) = StampDefs[k];
            using var part = new Bitmap(SplitPath(dir, piece));
            using var large = new Bitmap(740, 640, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(large))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;

                // 絵: 幅 540・高さ 450 の角の丸い四角(下寄せ)
                var pic = new RectangleF(100, 168, 540, 450);
                using var picPath = RoundRect(pic, 34);
                // 文字: 2 行(1 行目は少し小さく)。横は真ん中、上から置く
                using var family = new FontFamily("HGPSoeiKakupoptai");
                var (text1, spans1) = Parse(line1);
                var (text2, spans2) = Parse(line2);
                float size1 = FitSize(family, text1, 118, 560), size2 = FitSize(family, text2, 118, 640);
                using var t1 = TextPath(family, text1, size1, 370, 26);
                using var t2 = TextPath(family, text2, size2, 370, 26 + size1 * 0.98f);
                using var all = new GraphicsPath();
                all.AddPath(picPath, false);
                all.AddPath(t1, false);
                all.AddPath(t2, false);

                // フチ: 外側の薄い灰色 → 白
                using (var pen = new Pen(Color.FromArgb(70, 120, 130, 160), 40) { LineJoin = LineJoin.Round }) g.DrawPath(pen, all);
                using (var pen = new Pen(Color.White, 32) { LineJoin = LineJoin.Round }) g.DrawPath(pen, all);
                using (var brush = new SolidBrush(Color.White)) g.FillPath(brush, all);

                // 絵をコマから切り抜いて置く(幅 cw のところを、四角の縦横の比で)
                float sw = part.Width * cw, sh = sw * pic.Height / pic.Width;
                if (sh > part.Height * (1 - cy)) { sh = part.Height * (1 - cy); sw = sh * pic.Width / pic.Height; }
                var src = new RectangleF(part.Width * cx, part.Height * cy, sw, sh);
                g.SetClip(picPath);
                g.DrawImage(part, pic, src, GraphicsUnit.Pixel);
                g.ResetClip();

                // 文字: 白い太いフチ → 色(強調する言葉はピンク)
                using (var pen = new Pen(Color.White, 20) { LineJoin = LineJoin.Round }) { g.DrawPath(pen, t1); g.DrawPath(pen, t2); }
                FillSpans(g, family, text1, spans1, size1, 370, 26, dark, pink);
                FillSpans(g, family, text2, spans2, size2, 370, 26 + size1 * 0.98f, dark, pink);

                // 星の飾り(右上): 金の大きい星と、ピンクの小さい星
                Sparkle(g, new PointF(668, 74), 44, Color.FromArgb(0xf5, 0xb9, 0x2e));
                Sparkle(g, new PointF(712, 36), 22, Color.FromArgb(0xf0, 0x7a, 0xb0));
                Sparkle(g, new PointF(74, 150), 20, Color.FromArgb(0x9a, 0xb6, 0xf0));
            }
            string largePath = Path.Combine(outDir, $"mitsuki_stamp_{k + 1}_large.png");
            large.Save(largePath, ImageFormat.Png);
            using (var small = new Bitmap(370, 320, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(small))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(large, new Rectangle(0, 0, 370, 320));
                }
                string smallPath = Path.Combine(outDir, $"mitsuki_stamp_{k + 1}.png");
                small.Save(smallPath, ImageFormat.Png);
                File.Copy(smallPath, Path.Combine(copyDir, Path.GetFileName(smallPath)), overwrite: true);
                Console.WriteLine($"{smallPath}(と _large)");
            }
            File.Copy(largePath, Path.Combine(copyDir, Path.GetFileName(largePath)), overwrite: true);
        }
    }

    /// <summary>[ ] で囲んだ所を強調として取り出す(文字と、強調する文字の範囲)。</summary>
    internal static (string Text, List<(int Start, int Length)> Spans) Parse(string line)
    {
        var spans = new List<(int, int)>();
        var text = new System.Text.StringBuilder();
        int start = -1;
        foreach (char ch in line)
        {
            if (ch == '[') start = text.Length;
            else if (ch == ']') { spans.Add((start, text.Length - start)); start = -1; }
            else text.Append(ch);
        }
        return (text.ToString(), spans);
    }

    /// <summary>文字の幅が <paramref name="maxWidth"/> に入る大きさ(<paramref name="size"/> より大きくしない)。</summary>
    internal static float FitSize(FontFamily family, string text, float size, float maxWidth)
    {
        using var path = new GraphicsPath();
        path.AddString(text, family, (int)FontStyle.Regular, size, PointF.Empty, StringFormat.GenericTypographic);
        float width = path.GetBounds().Width;
        return width > maxWidth ? size * maxWidth / width : size;
    }

    /// <summary>真ん中が <paramref name="centerX"/> になるように置いた文字の形。</summary>
    internal static GraphicsPath TextPath(FontFamily family, string text, float size, float centerX, float top)
    {
        var path = new GraphicsPath();
        path.AddString(text, family, (int)FontStyle.Regular, size, PointF.Empty, StringFormat.GenericTypographic);
        var b = path.GetBounds();
        using var m = new Matrix();
        m.Translate(centerX - b.Width / 2 - b.X, top - b.Y + size * 0.12f);
        path.Transform(m);
        return path;
    }

    /// <summary>文字を 1 文字ずつ塗る(強調の範囲はピンク、ほかは濃い色)。文字の並びは <see cref="TextPath"/> と同じ。</summary>
    internal static void FillSpans(Graphics g, FontFamily family, string text, List<(int Start, int Length)> spans, float size, float centerX, float top, Color normal, Color accent)
    {
        using var whole = TextPath(family, text, size, centerX, top);
        var b = whole.GetBounds();
        // 強調の前・中・後ろに分けて、それぞれの幅の所を塗る(形は同じ文字列から作るので、ずれない)
        var cuts = new List<(int Start, int End, bool Accent)>();
        int pos = 0;
        foreach (var (s, l) in spans.OrderBy(x => x.Start))
        {
            if (s > pos) cuts.Add((pos, s, false));
            cuts.Add((s, s + l, true));
            pos = s + l;
        }
        if (pos < text.Length) cuts.Add((pos, text.Length, false));
        foreach (var (s, e, isAccent) in cuts)
        {
            float x0 = s == 0 ? b.Left - 10 : b.Left + Boundary(family, text, s, size);
            float x1 = e == text.Length ? b.Right + 10 : b.Left + Boundary(family, text, e, size);
            g.SetClip(new RectangleF(x0, b.Top - 20, x1 - x0, b.Height + 40));
            using (var brush = new SolidBrush(isAccent ? accent : normal)) g.FillPath(brush, whole);
            g.ResetClip();
        }
    }

    /// <summary>
    /// <paramref name="count"/> 文字目の前の境目の位置(文字全体の左端から)。前の文字の右端と、次の文字の左端のまん中。
    /// </summary>
    static float Boundary(FontFamily family, string text, int count, float size)
    {
        RectangleF Ink(string s)
        {
            using var p = new GraphicsPath();
            p.AddString(s, family, (int)FontStyle.Regular, size, PointF.Empty, StringFormat.GenericTypographic);
            return p.GetBounds();
        }
        float left = Ink(text).Left;
        float prevRight = Ink(text[..count]).Right;
        float nextRight = Ink(text[..(count + 1)]).Right;
        float nextLeft = nextRight - Ink(text[count].ToString()).Width;
        return (prevRight + Math.Max(prevRight, nextLeft)) / 2 - left;
    }

    /// <summary>4 本の光の筋の星。</summary>
    internal static void Sparkle(Graphics g, PointF c, float r, Color color)
    {
        var pts = new List<PointF>();
        for (int i = 0; i < 8; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 4;
            float rr = i % 2 == 0 ? r : r * 0.28f;
            pts.Add(new PointF(c.X + (float)Math.Cos(a) * rr, c.Y + (float)Math.Sin(a) * rr));
        }
        using var path = new GraphicsPath();
        path.AddPolygon(pts.ToArray());
        using (var pen = new Pen(Color.White, 8) { LineJoin = LineJoin.Round }) g.DrawPath(pen, path);
        using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
    }

    internal static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static byte[] Pixels(Bitmap img)
    {
        using var copy = img.Clone(new Rectangle(0, 0, img.Width, img.Height), PixelFormat.Format32bppArgb);
        var bd = copy.LockBits(new Rectangle(0, 0, copy.Width, copy.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var bytes = new byte[bd.Stride * bd.Height];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, bytes, 0, bytes.Length);
        copy.UnlockBits(bd);
        return bytes;   // B, G, R, A の順(幅 × 4 = Stride)
    }

    internal static Bitmap Resize(Bitmap img, int width)
    {
        int height = (int)Math.Round(img.Height * (double)width / img.Width);
        var result = new Bitmap(width, height);
        using var g = Graphics.FromImage(result);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(img, 0, 0, width, height);
        return result;
    }

    internal static void SaveJpeg(Bitmap img, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 85L);
        img.Save(path, jpeg, parameters);
        img.Dispose();
        Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB)");
    }
}
