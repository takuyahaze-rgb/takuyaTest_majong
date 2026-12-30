// 麻雀 Web 版の掛け声 WAV を作るツール。
// Windows の日本語音声合成(Haruka)で掛け声を読み上げ、短い効果音と重ねて
// src/Mahjong.Web/wwwroot/sounds/*.wav に書き出す(素材フォルダ mahjong_sounds/ にも同じものを置く)。
// すべての役の掛け声も sounds/yaku/ に書き出す。
// ヒロインの告白セリフ・自己紹介・選んだときのセリフも書き出す(Confession.cs)。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/VoiceGen(VOICEVOX の声を写すだけなら -- --voicevox、効果音だけなら -- --se、足した役 1 つの標準の声だけなら -- --only {ID})
// 出力先を変えるときは引数にフォルダを渡す。

using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using Mahjong.Web.Game;

const int SampleRate = 22050;

// --only {ID} を付けると、その役の標準の掛け声(sounds/yaku/{ID}.wav)だけを作る(ほかの声は書き換えない)
int onlyAt = Array.IndexOf(args, "--only");
if (onlyAt >= 0)
{
    string id = args.ElementAtOrDefault(onlyAt + 1) ?? throw new ArgumentException("--only のあとに役の ID を書いてください。");
    var only = YakuEffects.All.FirstOrDefault(e => e.Id == id) ?? throw new ArgumentException($"{id} という役の ID はありません。");
    string soundsDir = Path.Combine(FindRepoRoot(), "src", "Mahjong.Web", "wwwroot", "sounds");
    using var onlySynth = new SpeechSynthesizer();
    onlySynth.SelectVoice(onlySynth.GetInstalledVoices().Select(v => v.VoiceInfo).First(v => v.Culture.Name == "ja-JP").Name);
    var onlySfx = only.Tier switch { YakuTier.High => Sfx.Riichi, YakuTier.Yakuman => Sfx.Start, YakuTier.Limit => Sfx.Win, _ => Sfx.Yaku };
    float[] onlyMixed = Mix(MakeSfx(onlySfx), 0.55f, Speak(onlySynth, only.Reading, onlySfx), 1.0f,
        (int)(SampleRate * (onlySfx switch { Sfx.Win => 0.08, Sfx.Start => 0.35, _ => 0.04 })));
    Normalize(onlyMixed, 0.9f);
    string onlyPath = Path.Combine(soundsDir, "yaku", only.Id + ".wav");
    WriteWav(onlyPath, onlyMixed);
    Console.WriteLine($"{onlyPath} ({onlyMixed.Length / (double)SampleRate:0.00} 秒)");
    StoreAsset(onlyPath, "yaku");
    return;
}

// --alerts を付けると、対戦モードの持ち時間の警告音だけを書き出す(声は作り直さない)
bool alertsOnly = args.Contains("--alerts");
string outDir = args.Where((a, i) => !a.StartsWith("--") && (i == 0 || args[i - 1] is not ("--heroine-standard" or "--voicevox-heroine"))).FirstOrDefault()
    ?? Path.Combine(FindRepoRoot(), "src", "Mahjong.Web", "wwwroot", "sounds");
Directory.CreateDirectory(outDir);

// --se を付けると、効果音(牌を捨てる「パチッ」)だけを作る。素材フォルダ SoundEffect/ と、アプリの sounds/se/ に同じものを置く
if (args.Contains("--se"))
{
    string root = FindRepoRoot();
    var discard = Discard();
    foreach (var dir in new[] { Path.Combine(root, "SoundEffect"), Path.Combine(root, "src", "Mahjong.Web", "wwwroot", "sounds", "se") })
    {
        Directory.CreateDirectory(dir);
        WriteWav(Path.Combine(dir, "discard.wav"), discard);
    }
    Console.WriteLine("効果音: SoundEffect/discard.wav, wwwroot/sounds/se/discard.wav");
    return;
}

// --voicevox-make を付けると、起動している VOICEVOX で足りない役の声(ドラ・満貫など)を作って素材フォルダに置く(VoicevoxMake.cs)
// --heroine-standard {ID} を付けると、その子のセリフの標準の声(Windows の音声合成。sounds/heroine/・sounds/confession/)だけを作る
if (Array.IndexOf(args, "--heroine-standard") is int hs && hs >= 0)
{
    await Confession.GenerateAsync(outDir, args.ElementAtOrDefault(hs + 1) ?? throw new ArgumentException("--heroine-standard のあとに女の子の ID を書いてください。"));
    return;
}

// --voicevox-heroine {ID} を付けると、起動している VOICEVOX でヒロインのセリフの声を作って素材フォルダに置く(いまはずんだもんだけ。VoicevoxMake.cs)
if (Array.IndexOf(args, "--voicevox-heroine") is int hi && hi >= 0)
{
    await VoicevoxMake.MakeHeroineAsync(FindRepoRoot(), args.ElementAtOrDefault(hi + 1) ?? "zundamon");
    return;
}

if (args.Contains("--voicevox-make"))
{
    await VoicevoxMake.MakeAsync(FindRepoRoot());
    return;
}

// --voicevox を付けると、VOICEVOX で作った声(ずんだもん・四国めたん。素材フォルダ)を、前後の無音を削ってアプリに写すだけにする(Voicevox.cs)
if (args.Contains("--voicevox"))
{
    Voicevox.Copy(FindRepoRoot(), outDir);
    return;
}

// 対戦モードの持ち時間の警告音: 持ち時間を使い始めたとき(time_alert)と、残り 10 秒からの 1 秒ごと(time_tick)
WriteWav(Path.Combine(outDir, "time_alert.wav"), Alert());
WriteWav(Path.Combine(outDir, "time_tick.wav"), Tick());
Console.WriteLine("警告音: time_alert.wav, time_tick.wav");
StoreAsset(Path.Combine(outDir, "time_alert.wav"), "alerts");
StoreAsset(Path.Combine(outDir, "time_tick.wav"), "alerts");
if (alertsOnly) return;

// (ファイル名, 読み上げる文字, 効果音の種類)
(string Name, string Text, Sfx Sfx)[] calls =
[
    ("riichi", "リーチ", Sfx.Riichi),
    ("chi", "チー", Sfx.Call),
    ("pon", "ポン", Sfx.Call),
    ("kan", "カン", Sfx.Call),
    ("ron", "ロン", Sfx.Win),
    ("tsumo", "ツモ", Sfx.Win),
    ("ryukyoku", "りゅうきょく", Sfx.Draw),
    ("battle_start", "バトルスタート", Sfx.Start),
];

using var synth = new SpeechSynthesizer();
var japanese = synth.GetInstalledVoices()
    .Select(v => v.VoiceInfo)
    .FirstOrDefault(v => v.Culture.Name == "ja-JP")
    ?? throw new InvalidOperationException("日本語の音声合成ボイスが見つかりません。Windows の設定で日本語の音声を追加してください。");
synth.SelectVoice(japanese.Name);
Console.WriteLine($"ボイス: {japanese.Name}");

// 役の掛け声(sounds/yaku/{ID}.wav)。役の一覧と読み方は Mahjong.Web の YakuEffects.cs。効果音は役の格で変える
var voices = calls.Select(c => (Path: Path.Combine(outDir, c.Name + ".wav"), c.Text, c.Sfx))
    .Concat(YakuEffects.All.Select(e => (Path: Path.Combine(outDir, "yaku", e.Id + ".wav"), Text: e.Reading, Sfx: e.Tier switch
    {
        YakuTier.High => Sfx.Riichi,
        YakuTier.Yakuman => Sfx.Start,
        YakuTier.Limit => Sfx.Win,
        _ => Sfx.Yaku,
    })));
Directory.CreateDirectory(Path.Combine(outDir, "yaku"));

foreach (var (path, text, sfx) in voices)
{
    float[] voice = Speak(synth, text, sfx);
    float[] effect = MakeSfx(sfx);
    // 効果音の頭から少し遅らせて声を重ねる
    int voiceStart = (int)(SampleRate * (sfx switch { Sfx.Win => 0.08, Sfx.Start => 0.35, _ => 0.04 }));
    float[] mixed = Mix(effect, 0.55f, voice, 1.0f, voiceStart);
    Normalize(mixed, 0.9f);

    WriteWav(path, mixed);
    Console.WriteLine($"{path} ({mixed.Length / (double)SampleRate:0.00} 秒)");
    StoreAsset(path, Path.GetFileName(Path.GetDirectoryName(path)) == "yaku" ? "yaku" : "calls");
}

// ヒロインのセリフ(sounds/confession/・sounds/heroine/)
await Confession.GenerateAsync(outDir);

// ───── 声 ─────

static float[] Speak(SpeechSynthesizer synth, string text, Sfx sfx)
{
    // 和了は強く・高めに、流局は落ち着いた調子にする
    string prosody = sfx switch
    {
        Sfx.Win => "rate=\"+10%\" pitch=\"+25%\" volume=\"100\"",
        Sfx.Start => "rate=\"+5%\" pitch=\"+20%\" volume=\"100\"",
        Sfx.Draw => "rate=\"-5%\" pitch=\"-5%\" volume=\"100\"",
        _ => "rate=\"+15%\" pitch=\"+15%\" volume=\"100\"",
    };
    string ssml =
        "<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"ja-JP\">" +
        $"<prosody {prosody}>{text}</prosody></speak>";

    using var stream = new MemoryStream();
    synth.SetOutputToAudioStream(stream, new SpeechAudioFormatInfo(SampleRate, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
    synth.SpeakSsml(ssml);
    synth.SetOutputToNull();

    byte[] bytes = stream.ToArray();
    var samples = new float[bytes.Length / 2];
    for (int i = 0; i < samples.Length; i++)
        samples[i] = BitConverter.ToInt16(bytes, i * 2) / 32768f;
    return TrimSilence(samples);
}

/// <summary>前後の無音を削る(前は少しだけ残す)。</summary>
static float[] TrimSilence(float[] s)
{
    const float threshold = 0.01f;
    int start = Array.FindIndex(s, x => Math.Abs(x) > threshold);
    int end = Array.FindLastIndex(s, x => Math.Abs(x) > threshold);
    if (start < 0) return s;
    start = Math.Max(0, start - SampleRate / 100);
    end = Math.Min(s.Length - 1, end + SampleRate / 20);
    return s[start..(end + 1)];
}

// ───── 効果音 ─────

static float[] MakeSfx(Sfx sfx)
{
    var rng = new Random(1);
    return sfx switch
    {
        // 鳴き: 「カッ」という短い打撃音
        Sfx.Call => Render(0.18, t =>
        {
            double env = Math.Exp(-t * 28);
            double freq = 900 - 500 * Math.Min(1, t / 0.08);
            return env * (0.7 * Math.Sin(2 * Math.PI * freq * t) + 0.5 * (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 80));
        }),

        // リーチ: 駆け上がるきらめき
        Sfx.Riichi => Render(0.7, t =>
        {
            double v = 0;
            double[] notes = [659.3, 880, 1174.7, 1568];   // ミ・ラ・レ・ソ
            for (int i = 0; i < notes.Length; i++)
            {
                double start = i * 0.06;
                if (t < start) continue;
                double lt = t - start;
                v += Math.Exp(-lt * 6) * Math.Sin(2 * Math.PI * notes[i] * lt) * 0.4;
            }
            return v + 0.15 * (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 40);
        }),

        // 和了: 低い「ドン」+ 高い響き
        Sfx.Win => Render(1.1, t =>
        {
            double boom = Math.Exp(-t * 5) * Math.Sin(2 * Math.PI * (70 + 60 * Math.Exp(-t * 20)) * t);
            double hit = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 35) * 0.6;
            double bell = 0.3 * Math.Exp(-t * 3) * (Math.Sin(2 * Math.PI * 1046.5 * t) + 0.5 * Math.Sin(2 * Math.PI * 1568 * t));
            return boom + hit + bell;
        }),

        // バトルスタート: 銅鑼のような「ジャーン」+ 駆け上がる音
        Sfx.Start => Render(1.6, t =>
        {
            // 銅鑼: 整数倍でない倍音を重ねて、金属らしい響きにする
            double[] partials = [110, 163, 227, 298, 371];
            double gong = 0;
            for (int i = 0; i < partials.Length; i++)
                gong += Math.Sin(2 * Math.PI * partials[i] * t * (1 + 0.004 * Math.Sin(2 * Math.PI * 3 * t))) * Math.Exp(-t * (1.6 + i * 0.5)) / (i + 1);
            double hit = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 18) * 0.5;
            // 0.1 秒から 0.5 秒にかけて、音程が上がっていく音
            double rise = t is > 0.1 and < 0.6
                ? Math.Sin(2 * Math.PI * (400 + 1400 * (t - 0.1) / 0.5) * t) * Math.Sin(Math.PI * (t - 0.1) / 0.5) * 0.25
                : 0;
            return 0.8 * gong + hit + rise;
        }),

        // 役: 明るい 2 音の「キラン」
        Sfx.Yaku => Render(0.5, t =>
        {
            double v = Math.Exp(-t * 9) * Math.Sin(2 * Math.PI * 1318.5 * t) * 0.45;   // ミ
            if (t > 0.07) v += Math.Exp(-(t - 0.07) * 7) * Math.Sin(2 * Math.PI * 1975.5 * (t - 0.07)) * 0.4;   // シ
            return v + 0.1 * (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 60);
        }),

        // 流局: ゆっくり下がる音
        _ => Render(0.9, t =>
        {
            double freq = 520 * Math.Pow(0.5, t / 0.9);
            double env = Math.Min(1, t / 0.03) * Math.Exp(-t * 2.5);
            return 0.6 * env * (Math.Sin(2 * Math.PI * freq * t) + 0.3 * Math.Sin(2 * Math.PI * freq * 1.5 * t));
        }),
    };
}

static float[] Render(double seconds, Func<double, double> f)
{
    var s = new float[(int)(SampleRate * seconds)];
    for (int i = 0; i < s.Length; i++) s[i] = (float)f(i / (double)SampleRate);
    // 終わりがプツッと切れないよう、最後の 20ms で消す
    int fade = SampleRate / 50;
    for (int i = 0; i < fade && i < s.Length; i++) s[s.Length - 1 - i] *= i / (float)fade;
    return s;
}

// ───── 警告音 ─────

/// <summary>「ピポッ」と高い音から低い音へ 2 回鳴らす警告(倍音を少し足して、スマホの小さいスピーカーでも聞こえるように)。</summary>
static float[] Alert()
{
    float[] Tone(double hz, double seconds) => Render(seconds, t =>
        Math.Exp(-t * 9) * (Math.Sin(2 * Math.PI * hz * t) + 0.35 * Math.Sin(4 * Math.PI * hz * t) + 0.15 * Math.Sin(6 * Math.PI * hz * t)));
    var high = Tone(1046.5, 0.22);
    var low = Tone(784.0, 0.32);
    var s = Mix(high, 1f, low, 1f, (int)(SampleRate * 0.16));
    s = Mix(s, 1f, Mix(high, 1f, low, 1f, (int)(SampleRate * 0.16)), 1f, (int)(SampleRate * 0.5));
    Normalize(s, 0.85f);
    return s;
}

/// <summary>「ピッ」と短く鳴らす秒読みの音。</summary>
static float[] Tick()
{
    var s = Render(0.09, t => Math.Min(1, t * 400) * Math.Exp(-t * 30) * (Math.Sin(2 * Math.PI * 1568 * t) + 0.3 * Math.Sin(4 * Math.PI * 1568 * t)));
    Normalize(s, 0.8f);
    return s;
}


// ───── 効果音 ─────

/// <summary>
/// 牌を卓に置く「パチッ」。高い音の短いノイズ(牌の角が当たる音)に、すぐ消える 1.75kHz と 620Hz の響き(牌と卓の木の音)を重ねる。
/// 何度も鳴るので 0.12 秒と短くし、乱数は固定して毎回同じ音にする。
/// </summary>
static float[] Discard()
{
    var random = new Random(7);
    var s = new float[(int)(SampleRate * 0.12)];
    // ノイズを 3.2kHz あたりで響かせる(2 次の共振フィルター)
    double r = 0.94, c = 2 * r * Math.Cos(2 * Math.PI * 3200 / SampleRate), y1 = 0, y2 = 0;
    var click = new double[s.Length];
    for (int i = 0; i < s.Length; i++)
    {
        double t = i / (double)SampleRate;
        double noise = (random.NextDouble() * 2 - 1) * Math.Exp(-t * 300);
        double y = noise + c * y1 - r * r * y2;
        y2 = y1;
        y1 = y;
        click[i] = y;
    }
    double clickMax = click.Max(Math.Abs);
    for (int i = 0; i < s.Length; i++)
    {
        double t = i / (double)SampleRate;
        double knock = Math.Min(1, t * 4000) * (Math.Exp(-t * 80) * Math.Sin(2 * Math.PI * 1750 * t) + 0.6 * Math.Exp(-t * 55) * Math.Sin(2 * Math.PI * 620 * t));
        s[i] = (float)(0.75 * click[i] / clickMax + 0.55 * knock);
    }
    int fade = SampleRate / 100;   // 最後の 10ms で消す
    for (int i = 0; i < fade; i++) s[s.Length - 1 - i] *= i / (float)fade;
    Normalize(s, 0.8f);
    return s;
}
// ───── 合成・書き出し ─────

static float[] Mix(float[] a, float gainA, float[] b, float gainB, int offsetB)
{
    var result = new float[Math.Max(a.Length, offsetB + b.Length)];
    for (int i = 0; i < a.Length; i++) result[i] += a[i] * gainA;
    for (int i = 0; i < b.Length; i++) result[offsetB + i] += b[i] * gainB;
    return result;
}

static void Normalize(float[] s, float peak)
{
    float max = s.Max(Math.Abs);
    if (max <= 0) return;
    float k = peak / max;
    for (int i = 0; i < s.Length; i++) s[i] *= k;
}

/// <summary>16bit モノラルの WAV を書く。</summary>
static void WriteWav(string path, float[] samples)
{
    using var w = new BinaryWriter(File.Create(path));
    int dataSize = samples.Length * 2;
    w.Write("RIFF"u8);
    w.Write(36 + dataSize);
    w.Write("WAVE"u8);
    w.Write("fmt "u8);
    w.Write(16);                    // fmt チャンクの大きさ
    w.Write((short)1);              // PCM
    w.Write((short)1);              // モノラル
    w.Write(SampleRate);
    w.Write(SampleRate * 2);        // 1 秒あたりのバイト数
    w.Write((short)2);              // 1 サンプルのバイト数
    w.Write((short)16);             // ビット数
    w.Write("data"u8);
    w.Write(dataSize);
    foreach (float x in samples)
        w.Write((short)Math.Clamp(x * 32767f, short.MinValue, short.MaxValue));
}

/// <summary>作った音を素材フォルダ mahjong_sounds/{sub}/ にも置く(アプリ用の wwwroot/sounds/ と同じもの)。</summary>
static void StoreAsset(string file, string sub)
{
    // 出力先を引数で別のフォルダにしたとき(試しに作るときなど)は、素材フォルダを書き換えない
    string appSounds = Path.GetFullPath(Path.Combine(FindRepoRoot(), "src", "Mahjong.Web", "wwwroot", "sounds"));
    if (!Path.GetFullPath(file).StartsWith(appSounds + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;
    string dir = Path.Combine(FindRepoRoot(), "mahjong_sounds", sub);
    Directory.CreateDirectory(dir);
    File.Copy(file, Path.Combine(dir, Path.GetFileName(file)), overwrite: true);
}

/// <summary>Mahjong.sln のあるフォルダを探す。</summary>
static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Mahjong.sln が見つかりません。出力先フォルダを引数で指定してください。");
}

enum Sfx { Call, Riichi, Win, Draw, Start, Yaku }
