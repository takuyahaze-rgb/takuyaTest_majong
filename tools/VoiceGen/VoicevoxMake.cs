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

    /// <summary>
    /// ヒロインのセリフ(自己紹介・選んだとき・ハートの一言・負けたとき・告白(相棒認定))を、VOICEVOX のずんだもん(ノーマル)で作る。
    /// 素材フォルダ HerionImage/{名前}Voice に、VOICEVOX が書き出すのと同じ形の名前(「001_ずんだもん（ノーマル）_「ボクはずんだもん、….wav」)で置き、
    /// 保管フォルダ mahjong_zundamon_route/voice/ にも同じものを置く。すでにあるセリフは作り直さない。作ったあとは -- --voicevox でアプリに写す。
    /// </summary>
    public static async Task MakeHeroineAsync(string repoRoot, string heroineId)
    {
        var heroine = Mahjong.Web.Game.HeroineCatalog.Find(heroineId) ?? throw new ArgumentException($"{heroineId} という女の子はいません。");
        if (heroineId != "zundamon") throw new ArgumentException("いまはずんだもんの声だけ作れます。");
        const string label = "ずんだもん（ノーマル）";
        string dir = Path.Combine(repoRoot, "HerionImage", "ZundamonVoice");
        string store = Path.Combine(repoRoot, "mahjong_zundamon_route", "voice");
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(store);
        var lines = new List<string> { heroine.SelfIntro, heroine.SelectLine };
        lines.AddRange(heroine.Reactions);
        if (heroine.LossLine is { } loss) lines.Add(loss);
        lines.AddRange(heroine.ConfessionLines);

        var files = Directory.GetFiles(dir, "*.wav");
        int number = files.Select(f => int.TryParse(Path.GetFileName(f).Split('_')[0], out int n) ? n : 0).DefaultIfEmpty(0).Max();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        foreach (string text in lines)
        {
            string head = FileHead(text);
            string? old = files.FirstOrDefault(f => Path.GetFileName(f).Contains("_「" + head));
            if (old is not null)
            {
                Console.WriteLine($"{Path.GetFileName(old)}: もうあるので作りません。");
                File.Copy(old, Path.Combine(store, Path.GetFileName(old)), overwrite: true);
                continue;
            }
            string spoken = Readings.Aggregate(text, (s, r) => s.Replace(r.Text, r.Kana));
            using var query = await http.PostAsync($"{Engine}/audio_query?speaker={ZundamonNormal}&text={Uri.EscapeDataString(spoken)}", null);
            query.EnsureSuccessStatusCode();
            string json = await query.Content.ReadAsStringAsync();
            using var synthesis = await http.PostAsync($"{Engine}/synthesis?speaker={ZundamonNormal}",
                new StringContent(json, Encoding.UTF8, "application/json"));
            synthesis.EnsureSuccessStatusCode();
            byte[] wav = await synthesis.Content.ReadAsByteArrayAsync();
            string name = $"{++number:000}_{label}_「{head}….wav";
            await File.WriteAllBytesAsync(Path.Combine(dir, name), wav);
            await File.WriteAllBytesAsync(Path.Combine(store, name), wav);
            Console.WriteLine($"{name}({wav.Length:N0} バイト)");
        }
    }

    /// <summary>ファイル名に入れるセリフの書き出し(16 文字まで。ファイル名に使えない ? ! などは全角にする)。</summary>
    private static string FileHead(string text)
    {
        string head = text[..Math.Min(16, text.Length)];
        return head.Replace('?', '？').Replace('!', '！').Replace(':', '：').Replace('/', '／').Replace('*', '＊')
            .Replace('"', '”').Replace('<', '＜').Replace('>', '＞').Replace('|', '｜').Replace('\\', '＼').TrimEnd();
    }
}
