using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

/// <summary>
/// 未羽(妹)(ID miu)の絵。HerionImage/Miu_imouto のコマの絵から、妹の本音(告白にあたる場面)の挿絵・特別な画像・スタンプを作る。
/// コマ 3〜8(「ぬいぐるみと歩む、温かな記憶」)と 9〜14(「うさぎと紡ぐ、紫髪少女の思い出」)は切り分けたもの(split_miu_{番号}_{場面}.png)が
/// フォルダにあるのでそれを使い、「夏色プールではしゃぐ少女 六景」は 6 コマに切り分けて 15〜20 にする。
/// 場面との対応は同じフォルダの「妹の本音 画像とセリフの対応.txt」。切り分け・文字の描き方は冬華(Fuyuka)と同じ。
/// 使い方(麻雀フォルダで): dotnet run --project tools/ImagePrep -- --miu
/// </summary>
static class Miu
{
    /// <summary>切り分ける絵(ファイル名, 横のコマ数, 縦のコマ数, 最初の番号)。</summary>
    static readonly (string File, int Cols, int Rows, int First)[] Sheets =
    [
        ("夏色プールではしゃぐ少女 六景.png", 2, 3, 15),   // 15〜20: 特別な画像
    ];

    /// <summary>妹の本音の場面の挿絵に使う番号(地の文 3、セリフ 4・5・10・7・8)。</summary>
    public static readonly int[] ConfessionNumbers = [3, 4, 5, 10, 7, 8];

    /// <summary>特別な画像に使うコマの番号(3〜20)。</summary>
    const int First = 3, Last = 20;

    const string Pop = "HGPSoeiKakupoptai";

    /// <summary>
    /// スタンプ(stamp/Miu/スタンプの文言.txt の 4 つ)。文言は 2 行で、[ ] で囲んだ言葉をピンクにする。
    /// Piece は使うコマの番号、X・Y・W はそのコマの中で使う所(コマの幅・高さを 1 とした左・上・幅。高さは幅から決める)。
    /// Font は文字の書体(ふつうはポップ体)。
    /// </summary>
    static readonly (string Line1, string Line2, int Piece, float X, float Y, float W, string Font)[] StampDefs =
    [
        ("お兄ちゃん、", "[がんばって]！", 12, 0.20f, 0.00f, 0.66f, Pop),   // 涙目で見上げて、応援する
        ("えへへ、", "[やったぁ]……！", 13, 0.04f, 0.00f, 0.66f, Pop),      // 目を閉じて、うれしそうに笑う
        ("むぅ……", "[未羽も]いるのに。", 4, 0.34f, 0.00f, 0.66f, Pop),     // ぬいぐるみを抱いて、少しすねた顔
        ("お兄ちゃん、", "[ありがとう]。", 10, 0.20f, 0.00f, 0.66f, Pop),   // ぬいぐるみで口元を隠して、はにかむ
    ];

    /// <summary>切り分けたコマのファイル(番号のあとに場面の説明が付いたもの split_miu_3_雀荘で向き合う.png があれば、それ)。</summary>
    static string SplitPath(string dir, int n) =>
        Directory.GetFiles(dir, $"split_miu_{n}_*.png").FirstOrDefault() ?? Path.Combine(dir, $"split_miu_{n}.png");

    public static void Run(string root, string dst)
    {
        string dir = Path.Combine(root, "HerionImage", "Miu_imouto");
        string assetDir = Path.Combine(root, "mahjong_miu_route", "images");
        Directory.CreateDirectory(assetDir);
        foreach (var (file, cols, rows, first) in Sheets)
        {
            using var sheet = new Bitmap(Path.Combine(dir, file));
            var rects = Fuyuka.SplitRects(sheet, cols, rows);
            for (int i = 0; i < rects.Count; i++)
            {
                using var part = sheet.Clone(rects[i], PixelFormat.Format32bppArgb);
                string split = SplitPath(dir, first + i);
                part.Save(split, ImageFormat.Png);
                Console.WriteLine($"{split} {rects[i].Width}×{rects[i].Height} (x={rects[i].X}, y={rects[i].Y})");
            }
        }
        for (int n = First; n <= Last; n++)
        {
            using var part = new Bitmap(SplitPath(dir, n));
            var kinds = ConfessionNumbers.Contains(n) ? new[] { "confession", "specials" } : new[] { "specials" };
            foreach (string kind in kinds) Fuyuka.SaveJpeg(Fuyuka.Resize(part, Math.Min(700, part.Width)), Path.Combine(dst, kind, $"miu_{n}.jpg"));
            Fuyuka.SaveJpeg(Fuyuka.Resize(part, Math.Min(700, part.Width)), Path.Combine(assetDir, $"miu_{n}.jpg"));
            Console.WriteLine($"miu_{n}.jpg ({string.Join("・", kinds)})");
        }
        MakeStamps(root, dir);
    }

    /// <summary>
    /// キャラクタースタンプを作る(冬華のスタンプと同じ形)。コマの絵を角の丸い四角に切り抜いて下に置き、上に 2 行の太い文字。
    /// 全体に白いフチ(と薄い灰色の外側の線)、右上に星の飾り。背景は透過。
    /// stamp/Miu/miu_stamp_{番号}.png(370×320。ゲームで使う)と _large.png(740×640)、同じものを HerionImage/Stamp/ にも置く。
    /// </summary>
    static void MakeStamps(string root, string dir)
    {
        string outDir = Path.Combine(root, "stamp", "Miu");
        string copyDir = Path.Combine(root, "HerionImage", "Stamp");
        Directory.CreateDirectory(outDir);
        Directory.CreateDirectory(copyDir);
        var dark = Color.FromArgb(0x5b, 0x3a, 0x8e);   // 未羽の色(ラベンダー)の濃いもの
        var pink = Color.FromArgb(0xe8, 0x4a, 0x8a);
        for (int k = 0; k < StampDefs.Length; k++)
        {
            var (line1, line2, piece, cx, cy, cw, font) = StampDefs[k];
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
                using var picPath = Fuyuka.RoundRect(pic, 34);
                // 文字: 2 行(1 行目は少し小さく)。横は真ん中、上から置く
                using var family = new FontFamily(font);
                var (text1, spans1) = Fuyuka.Parse(line1);
                var (text2, spans2) = Fuyuka.Parse(line2);
                float size1 = Fuyuka.FitSize(family, text1, 118, 560), size2 = Fuyuka.FitSize(family, text2, 118, 640);
                using var t1 = Fuyuka.TextPath(family, text1, size1, 370, 26);
                using var t2 = Fuyuka.TextPath(family, text2, size2, 370, 26 + size1 * 0.98f);
                using var all = new GraphicsPath();
                all.AddPath(picPath, false);
                all.AddPath(t1, false);
                all.AddPath(t2, false);

                // フチ: 外側の薄い灰色 → 白
                using (var pen = new Pen(Color.FromArgb(70, 130, 110, 160), 40) { LineJoin = LineJoin.Round }) g.DrawPath(pen, all);
                using (var pen = new Pen(Color.White, 32) { LineJoin = LineJoin.Round }) g.DrawPath(pen, all);
                using (var brush = new SolidBrush(Color.White)) g.FillPath(brush, all);

                // 絵をコマから切り抜いて置く(幅 cw のところを、四角の縦横の比で。高さが足りなければ高さに合わせる)
                float sw = part.Width * cw, sh = sw * pic.Height / pic.Width;
                if (sh > part.Height * (1 - cy)) { sh = part.Height * (1 - cy); sw = sh * pic.Width / pic.Height; }
                var src = new RectangleF(Math.Min(part.Width * cx, part.Width - sw), part.Height * cy, sw, sh);
                g.SetClip(picPath);
                g.DrawImage(part, pic, src, GraphicsUnit.Pixel);
                g.ResetClip();

                // 文字: 白い太いフチ → 色(強調する言葉はピンク)
                using (var pen = new Pen(Color.White, 20) { LineJoin = LineJoin.Round }) { g.DrawPath(pen, t1); g.DrawPath(pen, t2); }
                Fuyuka.FillSpans(g, family, text1, spans1, size1, 370, 26, dark, pink);
                Fuyuka.FillSpans(g, family, text2, spans2, size2, 370, 26 + size1 * 0.98f, dark, pink);

                // 星の飾り: 金の大きい星と、ピンク・ラベンダーの小さい星
                Fuyuka.Sparkle(g, new PointF(668, 74), 44, Color.FromArgb(0xf5, 0xb9, 0x2e));
                Fuyuka.Sparkle(g, new PointF(712, 36), 22, Color.FromArgb(0xf0, 0x7a, 0xb0));
                Fuyuka.Sparkle(g, new PointF(84, 600), 22, Color.FromArgb(0xb8, 0x9a, 0xf0));   // 左下(左上だと 2 行目の最初の字に重なり、「未」が「朱」に見える)
            }
            string largePath = Path.Combine(outDir, $"miu_stamp_{k + 1}_large.png");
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
                string smallPath = Path.Combine(outDir, $"miu_stamp_{k + 1}.png");
                small.Save(smallPath, ImageFormat.Png);
                File.Copy(smallPath, Path.Combine(copyDir, Path.GetFileName(smallPath)), overwrite: true);
                Console.WriteLine($"{smallPath}(と _large)");
            }
            File.Copy(largePath, Path.Combine(copyDir, Path.GetFileName(largePath)), overwrite: true);
        }
    }
}
