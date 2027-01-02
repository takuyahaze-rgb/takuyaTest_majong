// 麻雀 Web 版の演出画像を作るツール。
// ほかの演出(mahjong_effects/*.png)と同じ「黒い筆の帯 + 縁取りした太い文字 + 光」の調子で、
// 1024×576 の透過 PNG を src/Mahjong.Web/wwwroot/images/effects/ に書き出す。
// すべての役の演出画像も mahjong_yaku_effects/ と wwwroot/images/yaku/ に書き出す(役の一覧は Mahjong.Web の YakuEffects.cs)。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/EffectGen(足した役 1 つだけなら -- --only {ID})
// 出力先を変えるときは引数にフォルダを渡す。

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Mahjong.Web.Game;

const int Width = 1024;
const int Height = 576;

// --only {ID} を付けると、その役の演出画像だけを書き出す(足した役だけを作り、ほかの画像は書き換えない)
int onlyAt = Array.IndexOf(args, "--only");
if (onlyAt >= 0)
{
    string id = args.ElementAtOrDefault(onlyAt + 1) ?? throw new ArgumentException("--only のあとに役の ID を書いてください。");
    int index = YakuEffects.All.ToList().FindIndex(e => e.Id == id);
    if (index < 0) throw new ArgumentException($"{id} という役の ID はありません。");
    var only = YakuEffects.All[index];
    string repo = FindRepoRoot();
    string? onlySub = only.Label == only.Reading ? null : only.Reading;
    using var onlyBanner = DrawBanner(PickFont(), only.Label, onlySub, Palettes.For(only.Tier), seed: 100 + index);   // 全部を作るときと同じ模様
    foreach (var dir in new[] { Path.Combine(repo, "mahjong_yaku_effects"), Path.Combine(repo, "src", "Mahjong.Web", "wwwroot", "images", "yaku") })
    {
        onlyBanner.Save(Path.Combine(dir, only.Id + ".png"), ImageFormat.Png);
        Console.WriteLine(Path.Combine(dir, only.Id + ".png"));
    }
    return;
}

// --tables を付けると、雀卓の画像だけを作る(素材フォルダ mahjong_tables/ に絵を足したとき)
if (args.Contains("--tables"))
{
    MakeTables(FindRepoRoot());
    return;
}

// --stamps を付けると、対局中のスタンプの仮の画像(文字だけ)だけを作る(StampArt.cs)
if (args.Contains("--stamps"))
{
    string repo = FindRepoRoot();
    string assetDir = Path.Combine(repo, "mahjong_stamps");
    string appDir = Path.Combine(repo, "src", "Mahjong.Web", "wwwroot", "images", "stamps");
    Directory.CreateDirectory(assetDir);
    Directory.CreateDirectory(appDir);
    foreach (var stamp in Mahjong.Web.Game.Stamps.TextStamps)
    {
        using var img = StampArt.Draw(stamp);
        foreach (var p in new[] { Path.Combine(assetDir, stamp.Id + ".png"), Path.Combine(appDir, stamp.Id + ".png") })
        {
            img.Save(p, ImageFormat.Png);
            Console.WriteLine(p);
        }
    }
    // キャラクタースタンプ: 素材フォルダ stamp/{キャラ}/ の絵(スマホに合う 370×320 の方。_large は使わない)を写す。
    // 声は前後の無音を削るので tools/VoiceGen -- --voicevox で写す
    foreach (var stamp in Mahjong.Web.Game.Stamps.CharacterStamps)
    {
        var chara = Mahjong.Web.Game.Stamps.Characters.Single(c => c.Id == stamp.Character);
        string no = stamp.Id[(stamp.Id.LastIndexOf('_') + 1)..];
        string dir = Path.Combine(repo, "stamp", chara.Folder);
        string image = Path.Combine(dir, $"{chara.Id}_stamp_{no}.png");
        File.Copy(image, Path.Combine(appDir, stamp.Id + ".png"), overwrite: true);
        Console.WriteLine($"{Path.Combine(appDir, stamp.Id + ".png")} ← {image}");
    }
    return;
}

// --sheet を付けると、対戦のスコアシートの演出の音(発表前のドラムロール・合計を発表する音・1 位の人を発表する音・総合 1 位のファンファーレ)だけを作る(ResultEffects.cs)
if (args.Contains("--sheet"))
{
    string repo = FindRepoRoot();
    string assetDir = Path.Combine(repo, "mahjong_score_sheet_reveal", "sounds");
    Directory.CreateDirectory(assetDir);
    foreach (var (name, samples) in new[] { ("sheet_reveal", ResultEffects.SheetRevealSound()), ("sheet_top", ResultEffects.SheetTopSound()), ("sheet_drum", ResultEffects.SheetDrumSound()), ("sheet_reveal_top", ResultEffects.SheetRevealTopSound()) })
    {
        foreach (var p in new[] { Path.Combine(assetDir, name + ".wav"), Path.Combine(repo, "src", "Mahjong.Web", "wwwroot", "sounds", "se", name + ".wav") })
        {
            ResultEffects.WriteWav(p, samples);
            Console.WriteLine($"{p} ({samples.Length / 22050.0:0.00} 秒)");
        }
    }
    return;
}

// --result を付けると、和了したときの WIN・LOSE の演出の画像と効果音だけを作る(ほかの画像は書き換えない。ResultEffects.cs)
if (args.Contains("--result"))
{
    string repo = FindRepoRoot();
    string assetDir = Path.Combine(repo, "mahjong_result_effects");
    Directory.CreateDirectory(assetDir);
    foreach (var (name, label, palette) in new[] { ("win", "WIN", Palettes.Limit), ("lose", "LOSE", ResultEffects.Lose) })
    {
        using var banner = ResultEffects.DrawBadge(label, palette, name == "win" ? Color.FromArgb(255, 255, 200, 60) : Color.FromArgb(255, 110, 150, 230), sparkle: name == "win");
        foreach (var p in new[] { Path.Combine(assetDir, name + ".png"), Path.Combine(repo, "src", "Mahjong.Web", "wwwroot", "images", "effects", name + ".png") })
        {
            banner.Save(p, ImageFormat.Png);
            Console.WriteLine(p);
        }
    }
    foreach (var (name, samples) in new[] { ("win", ResultEffects.WinSound()), ("lose", ResultEffects.LoseSound()) })
    {
        foreach (var p in new[] { Path.Combine(assetDir, name + ".wav"), Path.Combine(repo, "src", "Mahjong.Web", "wwwroot", "sounds", "se", name + ".wav") })
        {
            ResultEffects.WriteWav(p, samples);
            Console.WriteLine($"{p} ({samples.Length / 22050.0:0.00} 秒)");
        }
    }
    return;
}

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
MakeTables(root);


// ───── 役の演出画像(すべての役・ドラ・満貫などの区切り) ─────
// 素材フォルダ mahjong_yaku_effects/ と、アプリ用の wwwroot/images/yaku/ に同じものを書き出す(縮小すると PNG の圧縮が効きにくく、かえって大きくなる)
string yakuAssetDir = Path.Combine(root, "mahjong_yaku_effects");
string yakuWebDir = Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "images", "yaku");
Directory.CreateDirectory(yakuAssetDir);
Directory.CreateDirectory(yakuWebDir);
for (int i = 0; i < YakuEffects.All.Count; i++)
{
    var e = YakuEffects.All[i];
    // 読み方は、名前がカタカナそのもの(ドラなど)のときは書かない
    string? sub = e.Label == e.Reading ? null : e.Name.StartsWith("役牌 ") ? $"役牌 {e.Reading}" : e.Reading;
    using var banner = DrawBanner(font, e.Label, sub, Palettes.For(e.Tier), seed: 100 + i);
    banner.Save(Path.Combine(yakuAssetDir, e.Id + ".png"), ImageFormat.Png);
    banner.Save(Path.Combine(yakuWebDir, e.Id + ".png"), ImageFormat.Png);
    Console.WriteLine($"{e.Name} → {e.Id}.png");
}
// ───── 帯の演出画像(バトルスタート・役) ─────

/// <summary>
/// 雀卓の画像(1280×720 の JPEG)を wwwroot/images/tables/ に作り、素材フォルダ mahjong_tables/ にも置く。
/// 羅紗の色・夕暮れのデッキ(ヒロインモードの背景)・素材フォルダに置いた絵(Tables.Photos)。
/// </summary>
static void MakeTables(string root)
{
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
    string tableAssetDir = Path.Combine(root, "mahjong_tables");
    foreach (var (source, id, _) in Tables.Photos)
    {
        using var photo = Tables.Photo(Path.Combine(tableAssetDir, source + ".png"), blur: 3);
        string photoPath = Path.Combine(tableDir, id + ".jpg");
        Tables.SaveJpeg(photo, photoPath);
        Console.WriteLine($"{photoPath} ({new FileInfo(photoPath).Length / 1024}KB)");
    }
    // 素材フォルダ mahjong_tables/ にも同じものを置く
    Directory.CreateDirectory(tableAssetDir);
    foreach (string jpg in Directory.GetFiles(tableDir, "*.jpg")) File.Copy(jpg, Path.Combine(tableAssetDir, Path.GetFileName(jpg)), overwrite: true);
}

static Bitmap DrawBattleStart(FontFamily family) => DrawBanner(family, "バトルスタート", null, Palettes.Normal, seed: 7);

/// <summary>
/// 黒い筆の帯の上に、縁取りした太い文字を置いた演出画像を描く。
/// <paramref name="sub"/> があれば、帯の下に小さく(読み方など)書く。
/// </summary>
static Bitmap DrawBanner(FontFamily family, string label, string? sub, Palette p, int seed)
{
    var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
    using var g = Graphics.FromImage(bmp);
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    g.Clear(Color.Transparent);

    var rng = new Random(seed);

    // 全体を少し右上がりに傾ける
    g.TranslateTransform(Width / 2f, Height / 2f);
    g.RotateTransform(-5);
    g.TranslateTransform(-Width / 2f, -Height / 2f);

    DrawSpeedLines(g, rng);
    DrawBrushBand(g, rng);
    DrawFlareLines(g, p.Flare);

    // 文字の形(パス)を作り、中央に置く。帯からはみ出す長さなら縮める
    using var text = new GraphicsPath();
    text.AddString(label, family, (int)FontStyle.Regular, 116, new PointF(0, 0), StringFormat.GenericTypographic);
    var b = text.GetBounds();
    using (var m = new Matrix())
    {
        const float maxWidth = 860, maxHeight = 150;
        float k = Math.Min(1f, Math.Min(maxWidth / b.Width, maxHeight / b.Height));
        m.Translate(Width / 2f, Height / 2f - 4);
        m.Scale(k, k);
        m.Translate(-(b.X + b.Width / 2), -(b.Y + b.Height / 2));
        text.Transform(m);
    }
    b = text.GetBounds();

    // 外側の光(太いペンを薄く何度も重ねて、ぼかしの代わりにする)
    for (int w = 64; w >= 28; w -= 6)
    {
        using var glow = new Pen(p.Glow, w) { LineJoin = LineJoin.Round };
        g.DrawPath(glow, text);
    }

    // 縁取り: 濃い色 → 白
    using (var dark = new Pen(p.Edge, 24) { LineJoin = LineJoin.Round })
        g.DrawPath(dark, text);
    using (var white = new Pen(Color.FromArgb(255, 255, 250, 235), 11) { LineJoin = LineJoin.Round })
        g.DrawPath(white, text);

    // 中身: 上から下へのグラデーション
    using (var fill = new LinearGradientBrush(new RectangleF(b.X, b.Y - 2, b.Width, b.Height + 4),
               Color.Empty, Color.Empty, LinearGradientMode.Vertical))
    {
        fill.InterpolationColors = new ColorBlend
        {
            Colors = p.Fill,
            Positions = Enumerable.Range(0, p.Fill.Length).Select(i => p.FillPositions?[i] ?? i / (float)(p.Fill.Length - 1)).ToArray(),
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

    // 帯の下の小さな文字(読み方)
    if (sub is not null)
    {
        using var small = new GraphicsPath();
        small.AddString(sub, family, (int)FontStyle.Regular, 46, new PointF(0, 0), StringFormat.GenericTypographic);
        var sb = small.GetBounds();
        using (var m = new Matrix())
        {
            m.Translate(Width / 2f - (sb.X + sb.Width / 2), 420 - (sb.Y + sb.Height / 2));
            small.Transform(m);
        }
        using (var edge = new Pen(Color.FromArgb(235, 14, 12, 16), 12) { LineJoin = LineJoin.Round })
            g.DrawPath(edge, small);
        using var white = new SolidBrush(Color.FromArgb(255, 255, 250, 235));
        g.FillPath(white, small);
    }

    // きらめき
    g.ResetTransform();
    DrawSparkle(g, 150, 170, 34);
    DrawSparkle(g, 890, 390, 40);
    DrawSparkle(g, 820, 150, 18);
    DrawSparkle(g, 230, 420, 16);
    for (int i = 0; i < 40 * p.ChipScale; i++)
    {
        float x = rng.Next(80, Width - 80), y = rng.Next(60, Height - 60);
        if (Math.Abs(y - Height / 2f) < 120) continue;   // 文字の上には散らさない
        float s = rng.Next(4, 10);
        using var chip = new SolidBrush(Color.FromArgb(rng.Next(120, 220), p.Chip));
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

/// <summary>帯の上下を走る光の線(色は 5 色: 左端・左・中央・右・右端)。</summary>
static void DrawFlareLines(Graphics g, Color[] colors)
{
    foreach (var (y, w) in new[] { (196f, 5f), (384f, 5f), (188f, 2f), (392f, 2f) })
    {
        using var brush = new LinearGradientBrush(new PointF(60, y), new PointF(Width - 60, y), Color.Empty, Color.Empty);
        brush.InterpolationColors = new ColorBlend
        {
            Colors = colors,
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
