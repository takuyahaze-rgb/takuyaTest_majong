// VOICEVOX(この PC で起動している VOICEVOX のエンジン)で、足りない役の声を作る。
// ずんだもん(あまあま)の役の声(mahjong_yaku_effects/voice/ずんだもん_あまあま)には、ドラ・赤ドラ・裏ドラと、満貫〜トリプル役満の区切りの声が無かったので、
// 同じ声で作って、VOICEVOX が書き出すのと同じ形の名前(「040_ずんだもん（あまあま）_ドラ.wav」)で素材フォルダに置く。
// すでにある声は作り直さない(上書きしない)。作ったあとは -- --voicevox でアプリに写す。
//
// 使い方(麻雀フォルダで。VOICEVOX を起動しておく): dotnet run --project tools/VoiceGen -- --voicevox-make

using System.Net.Http;
using System.Text;

static class VoicevoxMake
{
    /// <summary>VOICEVOX のエンジンの場所(VOICEVOX を起動すると、この PC の中だけで待ち受ける)。</summary>
    private const string Engine = "http://127.0.0.1:50021";

    /// <summary>ずんだもん(あまあま)の番号(エンジンの /speakers で確かめた値)。</summary>
    private const int ZundamonAmaama = 1;

    private const string Label = "ずんだもん（あまあま）";

    /// <summary>作る声(読み方。YakuEffects の読み方と同じ)。</summary>
    public static readonly string[] Missing =
    [
        "ドラ", "アカドラ", "ウラドラ",
        "マンガン", "ハネマン", "バイマン", "サンバイマン", "カゾエヤクマン", "ヤクマン", "ダブルヤクマン", "トリプルヤクマン",
    ];

    public static async Task MakeAsync(string repoRoot)
    {
        string dir = Path.Combine(repoRoot, "mahjong_yaku_effects", "voice", "ずんだもん_あまあま");
        var files = Directory.GetFiles(dir, "*.wav");
        int number = files.Select(f => int.TryParse(Path.GetFileName(f).Split('_')[0], out int n) ? n : 0).DefaultIfEmpty(0).Max();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        foreach (string kana in Missing)
        {
            if (files.Any(f => Path.GetFileNameWithoutExtension(f).EndsWith("_" + kana)))
            {
                Console.WriteLine($"{kana}: もうあるので作りません。");
                continue;
            }
            // 読み方から、読み上げの設定(アクセントなど)を作ってもらい、そのまま声にする
            using var query = await http.PostAsync($"{Engine}/audio_query?speaker={ZundamonAmaama}&text={Uri.EscapeDataString(kana)}", null);
            query.EnsureSuccessStatusCode();
            string json = await query.Content.ReadAsStringAsync();
            using var synthesis = await http.PostAsync($"{Engine}/synthesis?speaker={ZundamonAmaama}",
                new StringContent(json, Encoding.UTF8, "application/json"));
            synthesis.EnsureSuccessStatusCode();
            byte[] wav = await synthesis.Content.ReadAsByteArrayAsync();
            string path = Path.Combine(dir, $"{++number:000}_{Label}_{kana}.wav");
            await File.WriteAllBytesAsync(path, wav);
            Console.WriteLine($"{path}({wav.Length:N0} バイト)");
        }
    }

    /// <summary>ずんだもん(ノーマル)の番号(エンジンの /speakers で確かめた値)。ヒロインのセリフに使う。</summary>
    private const int ZundamonNormal = 3;

    /// <summary>そのままだと読み間違える言葉の読み方(VOICEVOX に渡すときだけ置き換える。ファイル名はもとのセリフのまま)。</summary>
    private static readonly (string Text, string Kana)[] Readings =
    [
        ("緑一色", "リューイーソー"), ("發", "ハツ"), ("大船", "おおぶね"), ("一局", "いっきょく"),
    ];

    /// <summary>セリフと声の対応表のファイル名(HerionImage/{名前}Voice に置く。1 行に「HerionImage からのファイルの場所 TAB セリフ」)。</summary>
    public const string LineMapName = "セリフと声.txt";

    /// <summary>
    /// ヒロインのセリフ(自己紹介・選んだとき・ハートの一言・負けたとき・告白(相棒認定))の声を、VOICEVOX のずんだもん(ノーマル)でそろえる。
    /// セリフごとに同じ文を読ませた声を作り、HerionImage/{名前}Voice か HerionImage/{名前}/voice(用意してもらった声)に中身がまったく同じファイルがあれば、
    /// それをそのセリフの声にする(作らない)。読み方を置き換えたもの・置き換えないもの、？ を 。 にしたものも試す。
    /// 無ければ、VOICEVOX が書き出すのと同じ形の名前(「015_ずんだもん（ノーマル）_「ボクはずんだもん、….wav」)で HerionImage/{名前}Voice に置き、
    /// 保管フォルダ mahjong_zundamon_route/voice/ にも置く。どのファイルがどのセリフの声かは対応表(<see cref="LineMapName"/>)に書き、
    /// -- --voicevox で写すときは対応表をいちばん優先する。作ったあとは -- --voicevox でアプリに写す。
    /// </summary>
    public static async Task MakeHeroineAsync(string repoRoot, string heroineId)
    {
        var heroine = Mahjong.Web.Game.HeroineCatalog.Find(heroineId) ?? throw new ArgumentException($"{heroineId} という女の子はいません。");
        if (heroineId != "zundamon") throw new ArgumentException("いまはずんだもんの声だけ作れます。");
        const string label = "ずんだもん（ノーマル）";
        string imageRoot = Path.Combine(repoRoot, "HerionImage");
        string dir = Path.Combine(imageRoot, "ZundamonVoice");
        string userDir = Path.Combine(imageRoot, "Zundamon", "voice");
        string store = Path.Combine(repoRoot, "mahjong_zundamon_route", "voice");
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(store);
        var lines = new List<string> { heroine.SelfIntro, heroine.SelectLine };
        lines.AddRange(heroine.Reactions);
        lines.AddRange(heroine.LossLines);
        lines.AddRange(heroine.MaxWinLines);
        lines.AddRange(heroine.ConfessionLines);

        // 用意してもらった声を先に、ここで作った声をあとに探す
        string[] candidates = new[] { userDir, dir }.Where(Directory.Exists)
            .SelectMany(d => Directory.GetFiles(d, "*.wav").OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)).ToArray();
        int number = Directory.GetFiles(dir, "*.wav").Select(f => int.TryParse(Path.GetFileName(f).Split('_')[0], out int n) ? n : 0).DefaultIfEmpty(0).Max();
        var map = new List<(string File, string Text)>();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        foreach (string text in lines)
        {
            string spoken = Readings.Aggregate(text, (s, r) => s.Replace(r.Text, r.Kana));
            // 読み方を置き換えた文(と、？ を 。 にした文)の声を先に探し、無ければ置き換えない文で探す(置き換えない文は読み間違えていることがある)
            string[][] groups = [[spoken, spoken.Replace('？', '。')], [text, text.Replace('？', '。')]];
            byte[]? made = null;
            string? same = null;
            var tried = new HashSet<string>();
            foreach (var group in groups)
            {
                var wavs = new List<byte[]>();
                foreach (string variant in group.Where(tried.Add)) wavs.Add(await SynthesizeAsync(http, variant));
                made ??= wavs.FirstOrDefault();
                same = candidates.FirstOrDefault(f => wavs.Any(w => SameVoice(f, w)));
                if (same is not null) break;
            }
            if (same is not null)
            {
                Console.WriteLine($"「{text[..Math.Min(16, text.Length)]}…」: {Path.GetRelativePath(imageRoot, same)} と同じ声なので、それを使います。");
                map.Add((Path.GetRelativePath(imageRoot, same), text));
                continue;
            }
            string name = $"{++number:000}_{label}_「{FileHead(text)}….wav";
            await File.WriteAllBytesAsync(Path.Combine(dir, name), made!);
            await File.WriteAllBytesAsync(Path.Combine(store, name), made!);
            map.Add((Path.GetRelativePath(imageRoot, Path.Combine(dir, name)), text));
            Console.WriteLine($"{name}({made!.Length:N0} バイト)を作りました。");
        }
        await File.WriteAllLinesAsync(Path.Combine(dir, LineMapName), map.Select(m => $"{m.File.Replace('\\', '/')}\t{m.Text}"));
        await File.WriteAllLinesAsync(Path.Combine(store, LineMapName), map.Select(m => $"{m.File.Replace('\\', '/')}\t{m.Text}"));   // 保管フォルダにも置く
        Console.WriteLine($"対応表: {Path.Combine(dir, LineMapName)}");
    }

    /// <summary>
    /// 対応表(<see cref="LineMapName"/>)を読む。セリフ → ファイルの場所(フルパス)。<paramref name="sourceDirs"/> のどこかにあれば読む。
    /// 対応表の場所は、対応表のあるフォルダの 1 つ上(HerionImage)から数える(HerionImage/{名前}Voice/勝敗ボイス のように 1 つ深いフォルダの対応表は、2 つ上から)。
    /// </summary>
    public static Dictionary<string, string> ReadLineMap(IEnumerable<string> sourceDirs)
    {
        var result = new Dictionary<string, string>();
        foreach (string d in sourceDirs)
        {
            string path = Path.Combine(d, LineMapName);
            if (!File.Exists(path)) continue;
            string baseDir = Path.GetDirectoryName(Path.GetFullPath(d))!;
            string upperDir = Path.GetDirectoryName(baseDir) ?? baseDir;
            foreach (string line in File.ReadAllLines(path))
                if (line.Split('\t', 2) is [var file, var text])
                {
                    string full = Path.GetFullPath(Path.Combine(baseDir, file));
                    if (!File.Exists(full)) full = Path.GetFullPath(Path.Combine(upperDir, file));
                    result[text] = full;
                }
        }
        return result;
    }

    /// <summary>ファイルの声が <paramref name="wav"/> と同じか(大きさが同じで、違うバイトが 1000 分の 1 以下。VOICEVOX は同じ文でもごくまれに 1 バイトほど違う声を返す)。</summary>
    private static bool SameVoice(string file, byte[] wav)
    {
        if (new FileInfo(file).Length != wav.Length) return false;
        byte[] data = File.ReadAllBytes(file);
        int diff = 0;
        for (int i = 0; i < data.Length; i++) if (data[i] != wav[i] && ++diff > wav.Length / 1000) return false;
        return true;
    }

    private static async Task<byte[]> SynthesizeAsync(HttpClient http, string text)
    {
        using var query = await http.PostAsync($"{Engine}/audio_query?speaker={ZundamonNormal}&text={Uri.EscapeDataString(text)}", null);
        query.EnsureSuccessStatusCode();
        string json = await query.Content.ReadAsStringAsync();
        using var synthesis = await http.PostAsync($"{Engine}/synthesis?speaker={ZundamonNormal}",
            new StringContent(json, Encoding.UTF8, "application/json"));
        synthesis.EnsureSuccessStatusCode();
        return await synthesis.Content.ReadAsByteArrayAsync();
    }

    /// <summary>ファイル名に入れるセリフの書き出し(16 文字まで。ファイル名に使えない ? ! などは全角にする)。</summary>
    private static string FileHead(string text)
    {
        string head = text[..Math.Min(16, text.Length)];
        return head.Replace('?', '？').Replace('!', '！').Replace(':', '：').Replace('/', '／').Replace('*', '＊')
            .Replace('"', '”').Replace('<', '＜').Replace('>', '＞').Replace('|', '｜').Replace('\\', '＼').TrimEnd();
    }
}
