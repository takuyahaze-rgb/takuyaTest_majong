// 対局中に出すスタンプの仮の画像(文字だけ)。吹き出しの形に、スタンプの文字を太い字で入れる。
// スタンプの一覧(ID・文字・色)はアプリの Stamps.cs から読む。
// 素材フォルダ mahjong_stamps/ に保存し、アプリ用に wwwroot/images/stamps/ に写す。
// 絵のスタンプに差し替えるときは、同じ名前の正方形の透過 PNG を両方に置けばよい(このツールを動かすと仮の画像で上書きするので注意)。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/EffectGen -- --stamps

using System.Drawing;
using System.Drawing.Drawing2D;
using Mahjong.Web.Game;

static class StampArt
{
    private const int Size = 256;

    public static Bitmap Draw(Stamp stamp)
    {
        var color = ColorTranslator.FromHtml(stamp.Color);
        var bmp = new Bitmap(Size, Size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // 吹き出し(角の丸い四角 + 左下のしっぽ)
        var body = new RectangleF(14, 26, Size - 28, Size - 82);
        using var bubble = RoundRect(body, 44);
        bubble.FillMode = FillMode.Winding;   // 四角としっぽの重なりも塗る
        bubble.AddPolygon([new PointF(58, body.Bottom - 6), new PointF(42, Size - 18), new PointF(104, body.Bottom - 6)]);
        using (var shadow = (GraphicsPath)bubble.Clone())
        {
            using var m = new Matrix();
            m.Translate(0, 6);
            shadow.Transform(m);
            using var sb = new SolidBrush(Color.FromArgb(90, 0, 0, 0));
            g.FillPath(sb, shadow);
        }
        // 縁を太く描いてから中を白く塗る(四角としっぽのつなぎ目に線が残らず、外側の半分だけが縁として見える)
        using (var pen = new Pen(color, 16) { LineJoin = LineJoin.Round })
        {
            g.DrawPath(pen, bubble);
        }
        using (var fill = new LinearGradientBrush(body, Color.White, Color.FromArgb(255, 245, 247, 252), 90f))
        {
            g.FillPath(fill, bubble);
        }

        // 文字(Windows のフォントを焼き込むので、スマホのフォントに左右されない)
        var family = new[] { "HG創英角ゴシックUB", "Meiryo UI", "Yu Gothic UI", "MS Gothic" }
            .Select(n => FontFamily.Families.FirstOrDefault(f => f.Name == n)).First(f => f is not null)!;
        using var text = new GraphicsPath();
        text.AddString(stamp.Text, family, (int)FontStyle.Bold, 100, new PointF(0, 0), StringFormat.GenericTypographic);
        var b = text.GetBounds();
        using (var m = new Matrix())
        {
            float k = Math.Min((body.Width - 36) / b.Width, (body.Height - 40) / b.Height);
            m.Translate(body.X + body.Width / 2, body.Y + body.Height / 2);
            m.Scale(k, k);
            m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
            text.Transform(m);
        }
        using (var outline = new Pen(Color.White, 10) { LineJoin = LineJoin.Round })
        {
            g.DrawPath(outline, text);
        }
        using (var brush = new SolidBrush(color))
        {
            g.FillPath(brush, text);
        }
        return bmp;
    }

    private static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = radius * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
