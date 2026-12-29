using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

/// <summary>
/// 雀卓の画像(1280×720 の JPEG)を作る。羅紗は色ごとに、中央が明るく端が暗いグラデーションに
/// 細かい毛羽(ノイズ)を足して布らしく見せる。「夕暮れのデッキ」はヒロインモードの背景を暗くぼかして使う。
/// </summary>
static class Tables
{
    public const int Width = 1280;
    public const int Height = 720;

    /// <summary>羅紗の色(中央の色, 端の色)。ID は Mahjong.Web の TableSettings と合わせる。</summary>
    public static readonly (string Id, Color Center, Color Edge)[] Felts =
    [
        ("green", Color.FromArgb(46, 128, 87), Color.FromArgb(21, 70, 46)),
        ("blue", Color.FromArgb(44, 78, 150), Color.FromArgb(15, 28, 68)),
        ("wine", Color.FromArgb(138, 38, 60), Color.FromArgb(58, 12, 24)),
        ("pink", Color.FromArgb(200, 104, 146), Color.FromArgb(120, 44, 82)),
        ("black", Color.FromArgb(58, 58, 64), Color.FromArgb(12, 12, 15)),
    ];

    public static Bitmap Felt(Color center, Color edge, int seed)
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        var rng = new Random(seed);
        var data = bmp.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
        var row = new byte[data.Stride];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                // 中央(少し上)からの距離。楕円にして横長の卓に合わせる
                double dx = (x - Width / 2.0) / (Width * 0.62);
                double dy = (y - Height * 0.44) / (Height * 0.62);
                double t = Math.Clamp(Math.Sqrt(dx * dx + dy * dy), 0, 1);
                t = t * t * (3 - 2 * t);   // なめらかに変化させる
                // 毛羽: 細かいノイズ + 横方向にわずかに流れる筋
                double grain = (rng.NextDouble() - 0.5) * 10 + Math.Sin(y * 1.7 + x * 0.05) * 1.2;
                int i = x * 3;
                row[i] = Lerp(center.B, edge.B, t, grain);
                row[i + 1] = Lerp(center.G, edge.G, t, grain);
                row[i + 2] = Lerp(center.R, edge.R, t, grain);
            }
            Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
        }
        bmp.UnlockBits(data);
        return bmp;
    }

    /// <summary>写真を卓全体に広げ、ぼかして暗くする(牌が見やすいように)。</summary>
    public static Bitmap Photo(string path)
    {
        using var src = new Bitmap(path);
        // 縮小してから拡大すると、ぼかしの代わりになる
        using var small = new Bitmap(Width / 6, Height / 6);
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float k = Math.Max((float)small.Width / src.Width, (float)small.Height / src.Height);
            float w = src.Width * k, h = src.Height * k;
            g.DrawImage(src, (small.Width - w) / 2, (small.Height - h) / 2, w, h);
        }
        var bmp = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(small, new Rectangle(-8, -8, Width + 16, Height + 16));
            // 全体を暗くし、端をさらに暗くする
            using var dark = new SolidBrush(Color.FromArgb(120, 20, 10, 30));
            g.FillRectangle(dark, 0, 0, Width, Height);
            using var path2 = new GraphicsPath();
            path2.AddEllipse(-Width * 0.25f, -Height * 0.3f, Width * 1.5f, Height * 1.55f);
            using var vignette = new PathGradientBrush(path2)
            {
                CenterColor = Color.FromArgb(0, 0, 0, 0),
                SurroundColors = [Color.FromArgb(170, 0, 0, 0)],
            };
            g.FillRectangle(vignette, 0, 0, Width, Height);
        }
        return bmp;
    }

    public static void SaveJpeg(Bitmap bmp, string path)
    {
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var p = new EncoderParameters(1);
        p.Param[0] = new EncoderParameter(Encoder.Quality, 82L);
        bmp.Save(path, codec, p);
    }

    private static byte Lerp(byte a, byte b, double t, double grain) =>
        (byte)Math.Clamp(a + (b - a) * t + grain, 0, 255);
}
