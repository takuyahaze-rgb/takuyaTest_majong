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
// --icons を付けると、管理者画面などの小さなアイコン(icons/{名前}.png)だけを、分割済みの icon_{名前}.png から作り直す
if (args.Contains("--icons"))
{
    foreach (var (name, _, _) in faces)
    {
        using var face = new Bitmap(Path.Combine(iconDir, $"icon_{name}.png"));
        SaveCircleIcon(face, Path.Combine(dst, "icons", name + ".png"));
    }
    SaveZundamonIcon(root, dst);
    return;
}

// --zundamon を付けると、ゲストのずんだもんの絵(顔・特別な画像)だけを作り直す
if (args.Contains("--zundamon"))
{
    SaveZundamonPictures(root, dst);
    return;
}

// --hiyori を付けると、天野ひよりの告白の場面の絵・特別な画像だけを作り直す(告白の絵を差し替えたときに使う)
if (args.Contains("--hiyori"))
{
    SaveHiyoriPictures(root, dst);
    return;
}

// --fuyuka を付けると、水無瀬 冬華(ID mitsuki)の絵(HerionImage/HuyukaMinase の 6 コマの絵 4 枚の切り分け・告白の場面の絵・特別な画像・スタンプ)だけを作り直す
if (args.Contains("--fuyuka"))
{
    Fuyuka.Run(root, dst);
    return;
}

// --miu を付けると、未羽(妹)(ID miu)の絵(HerionImage/Miu_imouto のコマ。妹の本音の場面の絵・特別な画像・スタンプ)だけを作り直す
if (args.Contains("--miu"))
{
    Miu.Run(root, dst);
    return;
}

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
        SaveCircleIcon(face, Path.Combine(dst, "icons", name + ".png"));
    }
}
SaveZundamonIcon(root, dst);
SaveZundamonPictures(root, dst);
SaveHiyoriPictures(root, dst);
Fuyuka.Run(root, dst);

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

// ───── 特別画像(告白されたときにもらえる): Nichijou のシートをコマごとに分割する ─────
// 分割した原寸の PNG を HerionImage/Nichijou/split_{ID}_{番号}.png に保存し、アプリ用には横 700 の JPEG にする。
// 番号 1 は告白シーンで見せる絵。区切り線の位置は画像を見て決めた(斜めの区切りは内側で切る)
string nichijou = Path.Combine(src, "Nichijou");
string quartet = "放課後の後輩ヒロインズ四重奏.png";      // 2×2: 玲奈 / 美月(表記は氷見 美桜) / ひより / 美羽
string charSheet = "パステル美少女キャラクターシート.png";      // 2×2: 玲奈 / 美月 / ひより / 美羽
string expressions = "放課後の小悪魔ヒロイン表情シート.png"; // 上 2 コマ + 下 3 コマ: すべて玲奈
(string File, string Name, Rectangle Area)[] specials =
[
    (quartet, "rena_1", new(0, 0, 655, 605)),
    (quartet, "mitsuki_1", new(670, 0, 584, 605)),
    (quartet, "hiyori_1", new(0, 622, 615, 632)),
    (quartet, "miu_1", new(635, 622, 619, 632)),
    (charSheet, "rena_2", new(0, 0, 605, 622)),
    (charSheet, "mitsuki_2", new(632, 0, 622, 622)),
    (charSheet, "hiyori_2", new(0, 630, 605, 624)),
    (charSheet, "miu_2", new(632, 630, 622, 624)),
    (expressions, "rena_3", new(0, 0, 785, 675)),
    (expressions, "rena_4", new(808, 0, 446, 675)),
    (expressions, "rena_5", new(0, 684, 380, 570)),
    (expressions, "rena_6", new(415, 684, 340, 570)),
    (expressions, "rena_7", new(790, 684, 464, 570)),
];
foreach (var group in specials.GroupBy(s => s.File))
{
    using var img = new Bitmap(Path.Combine(nichijou, group.Key));
    foreach (var (_, name, area) in group)
    {
        string split = Path.Combine(nichijou, $"split_{name}.png");
        using (var piece = Crop(img, area, area.Width, area.Height))
            piece.Save(split, ImageFormat.Png);
        Console.WriteLine($"{split} (分割)");

        using var part = new Bitmap(split);
        int width = Math.Min(700, part.Width);
        Save(Resize(part, width), Path.Combine(dst, "specials", name + ".jpg"));
    }
}

// 切り分け済みでもらった特別画像(HerionImage/Nichijou/split_rena_8〜18.png): 分割せずに横 700 の JPEG にする
foreach (int n in Enumerable.Range(8, 11))
{
    using var part = new Bitmap(Path.Combine(nichijou, $"split_rena_{n}.png"));
    Save(Resize(part, Math.Min(700, part.Width)), Path.Combine(dst, "specials", $"rena_{n}.jpg"));
}

// ───── 告白シーンの挿絵: HerionImage/Nichijou/LoveSence_{ID}/split_{ID}_{番号}.png(吹き出しのない絵)─────
// 場面ごとにどの番号を出すかは Heroine.ConfessionSceneNumbers で決める
(string Name, int[] Numbers)[] confessionScenes =
[
    ("rena", [8, 14, 15, 16, 17, 18]),
];
foreach (var (name, numbers) in confessionScenes)
{
    string dir = Path.Combine(nichijou, $"LoveSence_{char.ToUpperInvariant(name[0])}{name[1..]}");
    foreach (int n in numbers)
    {
        using var part = new Bitmap(Path.Combine(dir, $"split_{name}_{n}.png"));
        Save(Resize(part, Math.Min(700, part.Width)), Path.Combine(dst, "confession", $"{name}_{n}.jpg"));
    }
}

// ───── ご褒美の絵(好感度が上がったときに 1 枚ランダムに出す) ─────
// 「桜灯りの四人、夕暮れの思い出」は 2×3 の 6 コマなので、コマごとに分割して 1 枚ずつご褒美の絵にする。
// 分割した原寸(623×414)の PNG を HerionImage/Hatsuhinode/split_memories_{番号}.png に保存し、アプリ用には JPEG にする。
// 区切りの白い線(横 624〜629・縦 415〜418 と 834〜838)は画像を調べて決めた。線のきわの色が混ざらないよう 1 ドット内側で切る
string hatsuhinode = Path.Combine(src, "Hatsuhinode");
using (var sheet = new Bitmap(Path.Combine(hatsuhinode, "桜灯りの四人、夕暮れの思い出.png")))
{
    int[] xs = [0, 631], ys = [0, 420, 840];
    int n = 0;
    foreach (int y in ys)
        foreach (int x in xs)
        {
            n++;   // 左上から右へ、上から下へ 1〜6
            string split = Path.Combine(hatsuhinode, $"split_memories_{n}.png");
            using (var piece = Crop(sheet, new Rectangle(x, y, 623, 414), 623, 414))
                piece.Save(split, ImageFormat.Png);
            Console.WriteLine($"{split} (6 分割)");

            using var part = new Bitmap(split);
            Save(Resize(part, part.Width), Path.Combine(dst, "pictures", $"memories_{n}.jpg"));
        }
}

// ほかのご褒美の絵: 横 1000 に縮める。Nichijou のシートは告白でもらえる特別画像にしたので、ここには入れない
(string Source, string Name)[] pictures =
[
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

/// <summary>
/// 管理者画面などの小さなアイコン(128×128 の PNG。表示は 52px で、高解像度の画面でもぼやけないよう大きめ)。
/// 元の絵は丸の外が白く、丸の縁に色の線があるので、丸の位置と縁の太さを画素から調べ、縁より内側の丸だけを切り抜いて、丸の外は透明にする。
/// </summary>
static void SaveCircleIcon(Bitmap face, string path, int size = 128)
{
    var (cx, cy, r) = InnerCircle(face);
    using var square = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(square))
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(face, new Rectangle(0, 0, size, size), new RectangleF(cx - r, cy - r, r * 2, r * 2), GraphicsUnit.Pixel);
    }
    using var icon = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(icon))
    using (var brush = new TextureBrush(square))
    {
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;   // 丸の縁をなめらかにする
        g.FillEllipse(brush, 0, 0, size, size);
    }
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    icon.Save(path, ImageFormat.Png);
    string assetDir = Path.Combine(FindRepoRoot(), "mahjong_heroine_icons");   // 素材フォルダにも同じものを置く
    Directory.CreateDirectory(assetDir);
    icon.Save(Path.Combine(assetDir, Path.GetFileName(path)), ImageFormat.Png);
    Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB。丸の中心 {cx:0},{cy:0} 半径 {r:0})");
}

/// <summary>
/// ずんだもんのアイコン(ヒロインのアイコンと同じ 128×128 の丸い PNG)。立ち絵(stamp/Zundamon/元画像)から顔のまわりを切り抜き、
/// 透明な背景には薄い緑を敷く。
/// </summary>
static void SaveZundamonIcon(string root, string dst, int size = 128)
{
    string source = Path.Combine(root, "stamp", "Zundamon", "元画像（吹き出し加工OK）", "zunmon030_こんにちは.png");
    using var art = new Bitmap(source);
    var crop = new RectangleF(1215, 1035, 1440, 1440);   // 顔のまわり(元画像 4063×7192 の座標)
    using var square = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(square))
    {
        g.Clear(Color.FromArgb(0xe4, 0xf6, 0xd8));
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(art, new Rectangle(0, 0, size, size), crop, GraphicsUnit.Pixel);
    }
    SaveCircle(square, Path.Combine(dst, "icons", "zundamon.png"));
}

/// <summary>
/// 天野ひよりの告白の絵(HerionImage/HiyoriAmano/split_hiyori_{番号}.png。1 枚 506×506 ほど)。保管フォルダ mahjong_hiyori_route/images/ にも同じものを置く。
/// - 3〜8: 「神社に咲く告白の瞬間」の 6 コマ(左上から右へ、上から下へ)。告白の場面の挿絵(confession/hiyori_{番号}.jpg)と特別な画像(specials/hiyori_{番号}.jpg)
/// - 9〜14: 「神社で出会う彼女の六つの表情」の 6 コマ。特別な画像だけ
/// どの場面にどの番号を出すかは Heroine.ConfessionSceneNumbers で決める。絵を差し替えるときは、同じ名前で置き直して -- --hiyori を実行する
/// </summary>
static void SaveHiyoriPictures(string root, string dst)
{
    string dir = Path.Combine(root, "HerionImage", "HiyoriAmano");
    string assetDir = Path.Combine(root, "mahjong_hiyori_route", "images");
    Directory.CreateDirectory(assetDir);
    for (int n = 3; n <= 14; n++)
    {
        using var part = new Bitmap(Path.Combine(dir, $"split_hiyori_{n}.png"));
        var targets = n <= 8 ? new[] { "confession", "specials" } : new[] { "specials" };
        foreach (string kind in targets)
            Save(Resize(part, Math.Min(700, part.Width)), Path.Combine(dst, kind, $"hiyori_{n}.jpg"));
        Save(Resize(part, Math.Min(700, part.Width)), Path.Combine(assetDir, $"hiyori_{n}.jpg"));
    }
}

/// <summary>
/// ゲストのずんだもんの絵(stamp/Zundamon/元画像 の立ち絵から)。素材フォルダ mahjong_zundamon_route/images/ にも同じものを置く。
/// - girls/zundamon.jpg: 顔(400×400。アイコンと同じところを切り抜き、薄い緑を敷く)
/// - specials/zundamon_1.jpg: ずんだ餅を持った立ち絵(相棒認定の場面)、zundamon_2.jpg: 手を振る立ち絵(どちらも 700×700。ずんだ色の背景に置く)
/// </summary>
static void SaveZundamonPictures(string root, string dst)
{
    string dir = Path.Combine(root, "stamp", "Zundamon", "元画像（吹き出し加工OK）");
    string assetDir = Path.Combine(root, "mahjong_zundamon_route", "images");
    Directory.CreateDirectory(assetDir);
    void SaveBoth(Bitmap img, string relative, string? copyName = null)
    {
        string path = Path.Combine(dst, relative);
        string copy = Path.Combine(assetDir, copyName ?? Path.GetFileName(relative));
        using (img)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var jpeg = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(Encoder.Quality, 85L);
            img.Save(path, jpeg, parameters);
            img.Save(copy, jpeg, parameters);
        }
        Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB)");
    }

    using (var hello = new Bitmap(Path.Combine(dir, "zunmon030_こんにちは.png")))
    {
        var face = new Bitmap(400, 400, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(face))
        {
            g.Clear(Color.FromArgb(0xe4, 0xf6, 0xd8));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(hello, new Rectangle(0, 0, 400, 400), new RectangleF(1215, 1035, 1440, 1440), GraphicsUnit.Pixel);
        }
        SaveBoth(face, Path.Combine("girls", "zundamon.jpg"));
        SaveBoth(Standing(hello, 2), Path.Combine("specials", "zundamon_2.jpg"));
    }
    using (var mochi = new Bitmap(Path.Combine(dir, "zunmon035＿おいしいのだ.png")))
        SaveBoth(Standing(mochi, 1), Path.Combine("specials", "zundamon_1.jpg"));

    // 相棒認定の場面の絵(HerionImage/Zundamon/zundamon_aibou_{1〜5}.png。1200×1200)。場面の挿絵(confession/zundamon_{番号})と、
    // アルバムの特別な画像(specials/zundamon_{番号 + 2})の両方に使う。保管フォルダには zundamon_aibou_{番号}.jpg で 1 枚だけ置く
    for (int n = 1; n <= 5; n++)
    {
        using var aibou = new Bitmap(Path.Combine(root, "HerionImage", "Zundamon", $"zundamon_aibou_{n}.png"));
        SaveBoth(Resize(aibou, 700), Path.Combine("confession", $"zundamon_{n}.jpg"), $"zundamon_aibou_{n}.jpg");
        Save(Resize(aibou, 700), Path.Combine(dst, "specials", $"zundamon_{n + 2}.jpg"));
    }

    // キャラクター選択画面の背景(ずんだもんだけを解放したとき)。用意してもらった WebP(PC 用 2560×1440・スマホの縦長用 1290×2796)を
    // そのまま写す(どちらも 300KB ほどで、縮めると JPEG のほうが大きくなるため)。PC 用はご褒美の絵にも使う
    foreach (var (from, to) in new[] { ("zundamon_bg_pc.webp", "zundamon_pc.webp"), ("zundamon_bg_sp.webp", "zundamon_sp.webp") })
    {
        string src = Path.Combine(root, "HerionImage", "Zundamon", from);
        string path = Path.Combine(dst, "backgrounds", to);
        File.Copy(src, path, overwrite: true);
        File.Copy(src, Path.Combine(assetDir, from), overwrite: true);
        Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB)");
    }

    // 立ち絵を、ずんだ色の明るい背景(真ん中が明るい丸いグラデーションと、小さな光の粒)の真ん中に置く
    static Bitmap Standing(Bitmap art, int seed)
    {
        const int size = 700;
        var bmp = new Bitmap(size, size, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.FromArgb(0x9f, 0xd8, 0x7c));
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(-size * 0.3f, -size * 0.3f, size * 1.6f, size * 1.6f);
            using var glow = new PathGradientBrush(path) { CenterColor = Color.FromArgb(0xf6, 0xff, 0xe8), SurroundColors = [Color.FromArgb(0x7c, 0xc4, 0x56)] };
            g.FillRectangle(glow, 0, 0, size, size);
        }
        var rng = new Random(seed);
        for (int i = 0; i < 26; i++)
        {
            float r = rng.Next(4, 14), x = rng.Next(0, size), y = rng.Next(0, size);
            using var dot = new SolidBrush(Color.FromArgb(rng.Next(70, 150), 255, 255, 230));
            g.FillEllipse(dot, x - r, y - r, r * 2, r * 2);
        }
        // 絵の透明な余白を除いた範囲に合わせて、高さいっぱい(上下に少し余白)に置く
        var box = OpaqueBounds(art);
        float k = (size * 0.94f) / box.Height;
        float w = box.Width * k, h = box.Height * k;
        g.DrawImage(art, new RectangleF((size - w) / 2, (size - h) / 2, w, h), box, GraphicsUnit.Pixel);
        return bmp;
    }

    // 透明でない画素の範囲(粗く調べる)
    static RectangleF OpaqueBounds(Bitmap img)
    {
        int minX = img.Width, minY = img.Height, maxX = 0, maxY = 0;
        var data = img.LockBits(new Rectangle(0, 0, img.Width, img.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            var row = new byte[stride];
            for (int y = 0; y < img.Height; y += 4)
            {
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + y * stride, row, 0, stride);
                for (int x = 0; x < img.Width; x += 4)
                {
                    if (row[x * 4 + 3] < 20) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        finally { img.UnlockBits(data); }
        return maxX <= minX ? new RectangleF(0, 0, img.Width, img.Height) : RectangleF.FromLTRB(minX, minY, maxX + 4, maxY + 4);
    }
}

/// <summary>正方形の絵を丸く切り抜き(丸の外は透明)、アプリ用と素材フォルダ(mahjong_heroine_icons)に保存する。</summary>
static void SaveCircle(Bitmap square, string path)
{
    int size = square.Width;
    using var icon = new Bitmap(size, size, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(icon))
    using (var brush = new TextureBrush(square))
    {
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;   // 丸の縁をなめらかにする
        g.FillEllipse(brush, 0, 0, size, size);
    }
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    icon.Save(path, ImageFormat.Png);
    string assetDir = Path.Combine(FindRepoRoot(), "mahjong_heroine_icons");   // 素材フォルダにも同じものを置く
    Directory.CreateDirectory(assetDir);
    icon.Save(Path.Combine(assetDir, Path.GetFileName(path)), ImageFormat.Png);
    Console.WriteLine($"{path} ({new FileInfo(path).Length / 1024}KB)");
}

/// <summary>
/// 丸いアイコンの絵から、縁の色の線より内側の丸(中心と半径)を求める。丸は絵の真ん中にある。
/// 外から中心へ 72 方向に調べ、白い余白が終わるところ(丸の外側)と、縁の線の色が続く長さ(縁の太さ)を調べる
/// (丸の内側が白っぽい方向があっても、中央値ならずれない)。縁と、縁の内側にある細い白い線・にじみが残らないよう、さらに 6px 内側にする。
/// </summary>
static (float Cx, float Cy, float R) InnerCircle(Bitmap img)
{
    float cx = (img.Width - 1) / 2f, cy = (img.Height - 1) / 2f;
    int max = Math.Min(img.Width, img.Height) / 2 - 1;
    static bool White(Color c) => c.A < 40 || (c.R > 238 && c.G > 238 && c.B > 238);
    static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 90;
    var outers = new List<int>();
    var rings = new List<int>();
    for (int k = 0; k < 72; k++)
    {
        double a = k * Math.PI * 2 / 72;
        Color At(int d) => img.GetPixel((int)Math.Round(cx + Math.Cos(a) * d), (int)Math.Round(cy + Math.Sin(a) * d));
        int d = max;
        while (d > max / 2 && White(At(d))) d--;   // 外から: 白い余白が終わるところ
        outers.Add(d);
        Color ring = At(Math.Max(d - 2, 0));
        int t = 0;
        while (t < max / 10 && Near(At(d - t), ring)) t++;   // 縁の線の色が続く長さ
        rings.Add(t);
    }
    outers.Sort();
    rings.Sort();
    // 丸の外側は内側寄り 1/4 の値(縁が絵の端で切れている方向があるため)、縁の太さは中央値
    return (cx, cy, outers[outers.Count / 4] - rings[rings.Count / 2] - 6);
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
