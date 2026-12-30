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
}
