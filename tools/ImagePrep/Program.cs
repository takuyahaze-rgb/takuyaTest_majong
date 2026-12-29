// HerionImage フォルダの元画像(1 枚 2〜4MB の PNG)を、ヒロインモード用に切り抜き・縮小して
// src/Mahjong.Web/wwwroot/images/heroine/ に JPEG で書き出す。スマホでも軽く読み込めるようにするため。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/ImagePrep
// 元画像は変更しない。画像を差し替えたら、下の一覧を直してもう一度実行する。

using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

string root = FindRepoRoot();
string src = Path.Combine(root, "HerionImage");
string dst = Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "images", "heroine");

// ───── 女の子の顔: アイコン画像(2×2 に丸いアイコンが並ぶ)を 4 分割する ─────
// 分割した原寸(620×620)の PNG を HerionImage/icon/icon_{名前}.png に保存し、
// アプリ用にはそれを 400×400 の JPEG に縮める
string iconDir = Path.Combine(src, "icon");
string icons = Path.Combine(iconDir, "パステル色の四人のアニメ少女たち.png");
(string Name, int X, int Y)[] faces =
[
    ("rena", 5, 5),        // 左上: 月城 玲奈
    ("mitsuki", 630, 5),   // 右上: 白河 美月
    ("hiyori", 5, 630),    // 左下: 天野 ひより
    ("miu", 630, 630),     // 右下: 望月 美羽
];
using (var sheet = new Bitmap(icons))
{
    foreach (var (name, x, y) in faces)
    {
        string split = Path.Combine(iconDir, $"icon_{name}.png");
        using (var piece = Crop(sheet, new Rectangle(x, y, 620, 620), 620, 620))
            piece.Save(split, ImageFormat.Png);
        Console.WriteLine($"{split} (4 分割)");

        using var face = new Bitmap(split);
        Save(Crop(face, new Rectangle(0, 0, 620, 620), 400, 400), Path.Combine(dst, "girls", name + ".jpg"));
    }
}

// ───── 背景(開始画面): 横 1600 に縮める ─────
(string Source, string Name)[] backgrounds =
[
    (Path.Combine("Hatsuhinode", "hatsuhinode_jinja_umi_kaku.png"), "deck"),
    (Path.Combine("Hatsuhinode", "桜と灯籠の夕映えデッキ.png"), "deck_girls"),
];
foreach (var (source, name) in backgrounds)
{
    using var img = new Bitmap(Path.Combine(src, source));
    Save(Resize(img, 1600), Path.Combine(dst, "backgrounds", name + ".jpg"));
}

// ───── ご褒美の絵(好感度が上がったときに 1 枚ランダムに出す): 横 1000 に縮める ─────
(string Source, string Name)[] pictures =
[
    (Path.Combine("Nichijou", "パステル美少女キャラクターシート.png"), "character_sheet"),
    (Path.Combine("Nichijou", "放課後の小悪魔ヒロイン表情シート.png"), "rena_expressions"),
    (Path.Combine("Nichijou", "放課後の後輩ヒロインズ四重奏.png"), "after_school"),
    (Path.Combine("Hatsuhinode", "桜灯りの四人、夕暮れの思い出.png"), "sunset_memories"),
    (Path.Combine("Hatsuhinode", "桜と灯籠の夕映えデッキ.png"), "sunset_deck"),
];
foreach (var (source, name) in pictures)
{
    using var img = new Bitmap(Path.Combine(src, source));
    Save(Resize(img, 1000), Path.Combine(dst, "pictures", name + ".jpg"));
}

// ───── 画像処理 ─────

/// <summary>横幅を <paramref name="width"/> に縮める(縦横比はそのまま)。</summary>
static Bitmap Resize(Bitmap img, int width)
{
    int height = (int)Math.Round(img.Height * (double)width / img.Width);
    return Crop(img, new Rectangle(0, 0, img.Width, img.Height), width, height);
}

/// <summary><paramref name="area"/> を切り抜いて、<paramref name="width"/>×<paramref name="height"/> に拡大・縮小する。</summary>
static Bitmap Crop(Bitmap img, Rectangle area, int width, int height)
{
    var result = new Bitmap(width, height, PixelFormat.Format24bppRgb);
    using var g = Graphics.FromImage(result);
    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    g.SmoothingMode = SmoothingMode.HighQuality;
    g.Clear(Color.White);   // 透過部分は白にする(JPEG は透過できない)
    g.DrawImage(img, new Rectangle(0, 0, width, height), area, GraphicsUnit.Pixel);
    return result;
}

/// <summary>品質 85 の JPEG で保存する。</summary>
static void Save(Bitmap img, string path)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
    using var parameters = new EncoderParameters(1);
    parameters.Param[0] = new EncoderParameter(Encoder.Quality, 85L);
    img.Save(path, jpeg, parameters);
    img.Dispose();
    Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB)");
}

/// <summary>Mahjong.sln のあるフォルダを探す。</summary>
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Mahjong.sln が見つかりません。");
}
