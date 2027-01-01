using Mahjong.Web.Game;
using Windows.Media.SpeechSynthesis;
using Windows.Storage.Streams;

/// <summary>
/// ヒロインのセリフ(告白・自己紹介・選んだとき)の音声を作る。セリフは Mahjong.Web の Heroine.cs(HeroineCatalog)から直接読む。
/// System.Speech では 1 種類の声しか使えないため、Windows の新しい音声合成(OneCore)を使い、
/// ヒロインごとに声の種類・高さ・速さを変えて個性を出す。
/// </summary>
static class Confession
{
    /// <summary>ヒロインごとの声(OneCore の声の名前の一部, 高さ 0〜2, 速さ 0.5〜6)。</summary>
    private static readonly Dictionary<string, (string Voice, double Pitch, double Rate)> Voices = new()
    {
        ["rena"] = ("Haruka", 1.12, 0.95),     // 甘えた小悪魔: 少し高く、ゆっくりめ
        ["mitsuki"] = ("Ayumi", 0.92, 0.88),   // 水無瀬 冬華(クール・毒舌): 低めで落ち着いて、ゆっくり
        ["hiyori"] = ("Haruka", 1.35, 1.12),   // 元気: 高く、早口
        ["miu"] = ("Ayumi", 1.22, 0.80),       // 未羽(妹。引っ込み思案): 高めで小さく、とてもゆっくり
        ["zundamon"] = ("Haruka", 1.4, 1.1),  // ゲストのずんだもん: とても高く、少し早口
    };

    /// <summary>読み間違えやすい言葉の読み方。</summary>
    private static readonly (string From, string To)[] Readings =
    [
        ("月城玲奈", "つきしろれな"),
        ("水無瀬冬華", "みなせふゆか"),
        ("冬華", "ふゆか"),
        ("天野ひより", "あまのひより"),
        ("未羽", "みう"),
        ("和了", "あがり"),
        ("緑一色", "りゅーいーそー"),
        ("發", "はつ"),
        ("大船", "おおぶね"),
        ("先輩", "せんぱい"),
        ("和了", "あがり"),
        ("アガリ", "あがり"),
        ("一発", "いっぱつ"),
        ("……", "、"),
        ("♡", ""),
    ];

    /// <summary>
    /// ヒロインのセリフの音声をすべて作る(告白セリフ・自己紹介・選んだときのセリフ)。
    /// <paramref name="soundsDir"/> は wwwroot/sounds。ファイルの置き場所は Heroine のパス(sounds/…)に合わせる。
    /// <paramref name="onlyHeroine"/> を渡すと、その子のセリフだけを作る(ほかの子の声は書き換えない)。
    /// </summary>
    public static async Task GenerateAsync(string soundsDir, string? onlyHeroine = null)
    {
        using var synth = new SpeechSynthesizer();
        foreach (var heroine in HeroineCatalog.All.Where(h => onlyHeroine is null || h.Id == onlyHeroine))
        {
            var (voiceName, pitch, rate) = Voices[heroine.Id];
            synth.Voice = SpeechSynthesizer.AllVoices.FirstOrDefault(v => v.Language == "ja-JP" && v.DisplayName.Contains(voiceName))
                ?? SpeechSynthesizer.AllVoices.First(v => v.Language == "ja-JP");
            synth.Options.AudioPitch = pitch;
            synth.Options.SpeakingRate = rate;
            Console.WriteLine($"{heroine.Name}: {synth.Voice.DisplayName} 高さ{pitch} 速さ{rate}");

            var lines = new List<(string Path, string Text)>
            {
                (heroine.IntroVoice, heroine.SelfIntro),
                (heroine.SelectVoice, heroine.SelectLine),
            };
            for (int i = 0; i < heroine.ConfessionLines.Count; i++)
                lines.Add((heroine.ConfessionVoice(i), heroine.ConfessionLines[i]));

            foreach (var (webPath, line) in lines)
            {
                string text = line;
                foreach (var (from, to) in Readings) text = text.Replace(from, to);

                using var stream = await synth.SynthesizeTextToStreamAsync(text);
                byte[] wav = await ReadAllAsync(stream);
                var (samples, sampleRate) = ParseWav(wav);
                samples = Trim(samples, sampleRate);
                Normalize(samples, 0.85f);

                string path = Path.Combine(soundsDir, webPath["sounds/".Length..]);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                WriteWav(path, samples, sampleRate);
                Console.WriteLine($"  {path} ({samples.Length / (double)sampleRate:0.0} 秒)");
            }
        }
    }

    private static async Task<byte[]> ReadAllAsync(SpeechSynthesisStream stream)
    {
        var bytes = new byte[stream.Size];
        using var reader = new DataReader(stream.GetInputStreamAt(0));
        await reader.LoadAsync((uint)stream.Size);
        reader.ReadBytes(bytes);
        return bytes;
    }

    /// <summary>16bit モノラルの WAV から、サンプルとサンプリング周波数を取り出す。</summary>
    private static (float[] Samples, int SampleRate) ParseWav(byte[] wav)
    {
        int sampleRate = 16000;
        int pos = 12;   // "RIFF" + 大きさ + "WAVE" の次から、チャンクを順に読む
        while (pos + 8 <= wav.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(wav, pos, 4);
            int size = BitConverter.ToInt32(wav, pos + 4);
            if (id == "fmt ")
            {
                short channels = BitConverter.ToInt16(wav, pos + 10);
                short bits = BitConverter.ToInt16(wav, pos + 22);
                if (channels != 1 || bits != 16) throw new InvalidOperationException($"想定外の形式です({channels}ch {bits}bit)");
                sampleRate = BitConverter.ToInt32(wav, pos + 12);
            }
            else if (id == "data")
            {
                int count = Math.Min(size, wav.Length - pos - 8) / 2;
                var samples = new float[count];
                for (int i = 0; i < count; i++) samples[i] = BitConverter.ToInt16(wav, pos + 8 + i * 2) / 32768f;
                return (samples, sampleRate);
            }
            pos += 8 + size + (size & 1);
        }
        throw new InvalidOperationException("WAV に data チャンクがありません");
    }

    /// <summary>前後の無音を削る(前後に少しだけ残す)。</summary>
    private static float[] Trim(float[] s, int sampleRate)
    {
        const float threshold = 0.01f;
        int start = Array.FindIndex(s, x => Math.Abs(x) > threshold);
        int end = Array.FindLastIndex(s, x => Math.Abs(x) > threshold);
        if (start < 0) return s;
        start = Math.Max(0, start - sampleRate / 50);
        end = Math.Min(s.Length - 1, end + sampleRate / 10);
        return s[start..(end + 1)];
    }

    private static void Normalize(float[] s, float peak)
    {
        float max = s.Max(Math.Abs);
        if (max <= 0) return;
        float k = peak / max;
        for (int i = 0; i < s.Length; i++) s[i] *= k;
    }

    private static void WriteWav(string path, float[] samples, int sampleRate)
    {
        using var w = new BinaryWriter(File.Create(path));
        int dataSize = samples.Length * 2;
        w.Write("RIFF"u8);
        w.Write(36 + dataSize);
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(16);
        w.Write((short)1);              // PCM
        w.Write((short)1);              // モノラル
        w.Write(sampleRate);
        w.Write(sampleRate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(dataSize);
        foreach (float x in samples)
            w.Write((short)Math.Clamp(x * 32767f, short.MinValue, short.MaxValue));
    }
}
