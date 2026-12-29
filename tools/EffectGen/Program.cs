// 麻雀 Web 版の演出画像を作るツール。
// ほかの演出(mahjong_effects/*.png)と同じ「黒い筆の帯 + 縁取りした太い文字 + 光」の調子で、
// 1024×576 の透過 PNG を src/Mahjong.Web/wwwroot/images/effects/ に書き出す。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/EffectGen
// 出力先を変えるときは引数にフォルダを渡す。

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

const int Width = 1024;
const int Height = 576;

string outDir = args.Length > 0
    ? args[0]
    : Path.Combine(FindRepoRoot(), "src", "Mahjong.Web", "wwwroot", "images", "effects");
Directory.CreateDirectory(outDir);

var font = PickFont();
Console.WriteLine($"フォント: {font.Name}");

string path = Path.Combine(outDir, "battle_start.png");
DrawBattleStart(font).Save(path, ImageFormat.Png);
Console.WriteLine(path);

// ───── ヒロインモードの牌の裏面(ピンク地 + 真ん中にハート) ─────
// アプリ用の SVG と、素材フォルダ(mahjong_tiles)用の SVG・PNG(600×840)を書き出す。
// 通常の裏面(mahjong_tiles/svg/back.svg)とは別の名前にして、上書きしない
string root = FindRepoRoot();
string backSvg = HeroineBack.Svg();
foreach (var svgPath in new[]
{
    Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "images", "heroine", "tiles", "back.svg"),
    Path.Combine(root, "mahjong_tiles", "svg", "back_heroine.svg"),
})
{
    File.WriteAllText(svgPath, backSvg);
    Console.WriteLine(svgPath);
}
string backPng = Path.Combine(root, "mahjong_tiles", "png", "back_heroine.png");
using (var png = HeroineBack.Png(scale: 2))
    png.Save(backPng, ImageFormat.Png);
Console.WriteLine(backPng);

// ───── 雀卓の画像(管理者画面で選ぶ) ─────
string tableDir = Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "images", "tables");
Directory.CreateDirectory(tableDir);
for (int i = 0; i < Tables.Felts.Length; i++)
{
    var (id, center, edge) = Tables.Felts[i];
    using var felt = Tables.Felt(center, edge, seed: i + 1);
    string feltPath = Path.Combine(tableDir, id + ".jpg");
    Tables.SaveJpeg(felt, feltPath);
    Console.WriteLine(feltPath);
}
using (var sunset = Tables.Photo(Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "images", "heroine", "backgrounds", "deck.jpg")))
{
    string sunsetPath = Path.Combine(tableDir, "sunset.jpg");
    Tables.SaveJpeg(sunset, sunsetPath);
    Console.WriteLine(sunsetPath);
}

// ───── バトルスタート ─────

static Bitmap DrawBattleStart(FontFamily family)
{
    var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
    using var g = Graphics.FromImage(bmp);
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    g.Clear(Color.Transparent);

    var rng = new Random(7);

    // 全体を少し右上がりに傾ける
    g.TranslateTransform(Width / 2f, Height / 2f);
    g.RotateTransform(-5);
    g.TranslateTransform(-Width / 2f, -Height / 2f);

    DrawSpeedLines(g, rng);
    DrawBrushBand(g, rng);
    DrawFlareLines(g);

    // 文字の形(パス)を作り、中央に置く
    using var text = new GraphicsPath();
    text.AddString("バトルスタート", family, (int)FontStyle.Regular, 116, new PointF(0, 0), StringFormat.GenericTypographic);
    var b = text.GetBounds();
    using (var m = new Matrix())
    {
        m.Translate(Width / 2f - (b.X + b.Width / 2), Height / 2f - (b.Y + b.Height / 2) - 4);
        text.Transform(m);
    }
    b = text.GetBounds();

    // 外側の光(太いペンを薄く何度も重ねて、ぼかしの代わりにする)
    for (int w = 64; w >= 28; w -= 6)
    {
        using var glow = new Pen(Color.FromArgb(26, 255, 120, 20), w) { LineJoin = LineJoin.Round };
        g.DrawPath(glow, text);
    }

    // 縁取り: こげ茶 → 白
    using (var dark = new Pen(Color.FromArgb(255, 70, 10, 8), 24) { LineJoin = LineJoin.Round })
        g.DrawPath(dark, text);
    using (var white = new Pen(Color.FromArgb(255, 255, 250, 235), 11) { LineJoin = LineJoin.Round })
        g.DrawPath(white, text);

    // 中身: 上が金、下が赤のグラデーション
    using (var fill = new LinearGradientBrush(new RectangleF(b.X, b.Y - 2, b.Width, b.Height + 4),
               Color.Empty, Color.Empty, LinearGradientMode.Vertical))
    {
        fill.InterpolationColors = new ColorBlend
        {
            Colors = [Color.FromArgb(255, 255, 246, 170), Color.FromArgb(255, 255, 196, 40), Color.FromArgb(255, 245, 100, 20), Color.FromArgb(255, 200, 30, 20)],
            Positions = [0f, 0.35f, 0.7f, 1f],
        };
        g.FillPath(fill, text);
    }

    // 文字の上半分に白いつや
    using (var shine = new LinearGradientBrush(new RectangleF(b.X, b.Y, b.Width, b.Height / 2),
               Color.FromArgb(110, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
    {
        var clip = g.Clip;
        g.SetClip(text);
        g.FillRectangle(shine, b.X, b.Y, b.Width, b.Height / 2);
        g.Clip = clip;
    }

    // きらめき
    g.ResetTransform();
    DrawSparkle(g, 150, 170, 34);
    DrawSparkle(g, 890, 390, 40);
    DrawSparkle(g, 820, 150, 18);
    DrawSparkle(g, 230, 420, 16);
    for (int i = 0; i < 40; i++)
    {
        float x = rng.Next(80, Width - 80), y = rng.Next(60, Height - 60);
        if (Math.Abs(y - Height / 2f) < 120) continue;   // 文字の上には散らさない
        float s = rng.Next(4, 10);
        using var chip = new SolidBrush(Color.FromArgb(rng.Next(120, 220), 255, 220, 150));
        g.FillPolygon(chip, [new PointF(x, y - s), new PointF(x + s / 3, y), new PointF(x, y + s), new PointF(x - s / 3, y)]);
    }
    return bmp;
}

/// <summary>うしろの白い集中線。</summary>
static void DrawSpeedLines(Graphics g, Random rng)
{
    for (int i = 0; i < 70; i++)
    {
        float y = rng.Next(120, Height - 120);
        float len = rng.Next(80, 320);
        float x = rng.NextDouble() < 0.5 ? rng.Next(0, 160) : rng.Next(Width - 160 - (int)len, Width - (int)len);
        using var pen = new Pen(Color.FromArgb(rng.Next(60, 160), 255, 255, 255), rng.Next(2, 6)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, x, y, x + len, y);
    }
}

/// <summary>黒い筆の帯。長さと太さの違う横線を重ね、端をかすれさせる。</summary>
static void DrawBrushBand(Graphics g, Random rng)
{
    const float top = 205, bottom = 375;
    for (int i = 0; i < 220; i++)
    {
        float y = top + (float)rng.NextDouble() * (bottom - top);
        float center = (y - top) / (bottom - top) - 0.5f;          // -0.5〜0.5
        float reach = 380 - Math.Abs(center) * 340;                // 帯の上下ほど短い
        float left = Width / 2f - reach - rng.Next(0, 110);
        float right = Width / 2f + reach + rng.Next(0, 110);
        int alpha = rng.Next(150, 235);
        using var pen = new Pen(Color.FromArgb(alpha, 14, 12, 16), rng.Next(4, 16)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pen, left, y, right, y);
    }
    // 真ん中は塗りつぶして文字の下を濃くする
    using var core = new SolidBrush(Color.FromArgb(235, 14, 12, 16));
    g.FillEllipse(core, Width / 2f - 380, top + 25, 760, bottom - top - 50);
}

/// <summary>帯の上下を走るオレンジの光の線。</summary>
static void DrawFlareLines(Graphics g)
{
    foreach (var (y, w) in new[] { (196f, 5f), (384f, 5f), (188f, 2f), (392f, 2f) })
    {
        using var brush = new LinearGradientBrush(new PointF(60, y), new PointF(Width - 60, y), Color.Empty, Color.Empty);
        brush.InterpolationColors = new ColorBlend
        {
            Colors = [Color.FromArgb(0, 255, 160, 40), Color.FromArgb(255, 255, 200, 80), Color.FromArgb(255, 255, 240, 200), Color.FromArgb(255, 255, 160, 40), Color.FromArgb(0, 255, 120, 20)],
            Positions = [0f, 0.25f, 0.5f, 0.8f, 1f],
        };
        using var pen = new Pen(brush, w);
        g.DrawLine(pen, 60, y, Width - 60, y);
    }
}

/// <summary>十字のきらめき。</summary>
static void DrawSparkle(Graphics g, float x, float y, float r)
{
    using var glow = new SolidBrush(Color.FromArgb(70, 255, 210, 120));
    g.FillEllipse(glow, x - r * 0.6f, y - r * 0.6f, r * 1.2f, r * 1.2f);
    PointF[] star =
    [
        new(x, y - r), new(x + r * 0.12f, y - r * 0.12f), new(x + r, y), new(x + r * 0.12f, y + r * 0.12f),
        new(x, y + r), new(x - r * 0.12f, y + r * 0.12f), new(x - r, y), new(x - r * 0.12f, y - r * 0.12f),
    ];
    using var white = new SolidBrush(Color.FromArgb(255, 255, 250, 225));
    g.FillPolygon(white, star);
}

/// <summary>太い日本語フォントを選ぶ(HG創英角ゴシックUB → 游ゴシック → メイリオ)。</summary>
static FontFamily PickFont()
{
    using var installed = new InstalledFontCollection();
    string[] wanted = ["HG創英角ｺﾞｼｯｸUB", "HG創英角ゴシックUB", "Yu Gothic UI", "Meiryo"];
    foreach (var name in wanted)
    {
        var f = installed.Families.FirstOrDefault(x => x.Name == name);
        if (f is not null) return new FontFamily(f.Name);
    }
    return FontFamily.GenericSansSerif;
}

/// <summary>Mahjong.sln のあるフォルダを探す。</summary>
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Mahjong.sln が見つかりません。出力先フォルダを引数で指定してください。");
}
