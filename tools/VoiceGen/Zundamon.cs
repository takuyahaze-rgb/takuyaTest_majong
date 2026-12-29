// ずんだもん(VOICEVOX)の声を、アプリで鳴らすファイルに写す。
// 元のファイルは素材フォルダ(mahjong_effects/voice・mahjong_yaku_effects/voice)のまま変えず、
// 前後の無音を削って、演出の名前(英字の ID)を付けて wwwroot/sounds/voices/zundamon/ に書き出す。
// 頭の無音(0.1〜0.4 秒)があると、演出の画像より声が遅れて聞こえ、役の掛け声は次の役に切り替わるときに途中で切れるため。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/VoiceGen -- --zundamon

static class Zundamon
{
    // 掛け声(元のファイル名の最後の「_」より後ろ → 演出の名前)
    private static readonly (string Kana, string Id)[] Calls =
    [
        ("バトルスターート", "battle_start"), ("チーー", "chi"), ("カンッ", "kan"), ("ポンッ", "pon"),
        ("リーチ", "riichi"), ("ロンッ", "ron"), ("リュウキョク", "ryukyoku"), ("ツモッ", "tsumo"),
    ];

    // 役の掛け声(→ YakuEffects の ID。役牌は「ヤクハイ」1 つで白・發・中・自風・場風を読む)。
    // ここを変えたら、アプリの VoiceSettings の ZundamonYaku も合わせる
    private static readonly (string Kana, string Id)[] Yaku =
    [
        ("リーチ", "riichi"), ("イッパツ", "ippatsu"), ("メンゼンチンツモ", "menzen_tsumo"), ("ヤクハイ", "yakuhai"),
        ("タンヤオ", "tanyao"), ("ピンフ", "pinfu"), ("イーペーコー", "iipeikou"), ("リンシャンカイホウ", "rinshan"),
        ("チャンカン", "chankan"), ("ハイテイ", "haitei"), ("ホウテイ", "houtei"), ("ダブルリーチ", "double_riichi"),
        ("サンショクドウジュン", "sanshoku"), ("イッキツウカン", "ittsu"), ("チャンタ", "chanta"), ("チートイツ", "chiitoitsu"),
        ("トイトイ", "toitoi"), ("サンアンコウ", "sanankou"), ("サンショクドウコウ", "sanshoku_doukou"), ("サンカンツ", "sankantsu"),
        ("ホンロウトウ", "honroutou"), ("ショウサンゲン", "shousangen"), ("ホンイツ", "honitsu"), ("リャンペーコー", "ryanpeikou"),
        ("ジュンチャン", "junchan"), ("チンイツ", "chinitsu"), ("コクシムソウ", "kokushi"), ("スーアンコウ", "suuankou"),
        ("ダイサンゲン", "daisangen"), ("ツーイーソー", "tsuuiisou"), ("リューイーソー", "ryuuiisou"), ("チンロウトウ", "chinroutou"),
        ("チューレンポウトウ", "chuuren"), ("ショウスーシー", "shousuushii"), ("ダイスーシー", "daisuushii"), ("スーカンツ", "suukantsu"),
        ("テンホウ", "tenhou"), ("チーホウ", "chiihou"), ("ナガシマンガン", "nagashi_mangan"),
    ];

    public static void Copy(string repoRoot, string soundsDir)
    {
        string outDir = Path.Combine(soundsDir, "voices", "zundamon");
        CopyAll(Path.Combine(repoRoot, "mahjong_effects", "voice"), outDir, Calls);
        CopyAll(Path.Combine(repoRoot, "mahjong_yaku_effects", "voice"), Path.Combine(outDir, "yaku"), Yaku);
    }

    private static void CopyAll(string sourceDir, string outDir, (string Kana, string Id)[] names)
    {
        Directory.CreateDirectory(outDir);
        var files = Directory.GetFiles(sourceDir, "*.wav");
        foreach (var (kana, id) in names)
        {
            string source = files.SingleOrDefault(f => Path.GetFileNameWithoutExtension(f).EndsWith("_" + kana))
                ?? throw new FileNotFoundException($"{sourceDir} に「{kana}」の声がありません。");
            var (rate, samples) = ReadWav(source);
            short[] trimmed = Trim(samples, rate);
            string path = Path.Combine(outDir, id + ".wav");
            WriteWav(path, rate, trimmed);
            Console.WriteLine($"{path} ({samples.Length / (double)rate:0.00} 秒 → {trimmed.Length / (double)rate:0.00} 秒)");
        }
    }

    /// <summary>前の無音を 0.02 秒、後ろの無音を 0.08 秒だけ残して削る。</summary>
    private static short[] Trim(short[] s, int rate)
    {
        const int threshold = 330;   // 最大の約 1%
        int start = Array.FindIndex(s, x => Math.Abs((int)x) > threshold);
        int end = Array.FindLastIndex(s, x => Math.Abs((int)x) > threshold);
        if (start < 0) return s;
        start = Math.Max(0, start - rate / 50);
        end = Math.Min(s.Length - 1, end + rate * 8 / 100);
        return s[start..(end + 1)];
    }

    /// <summary>16bit モノラルの WAV を読む(VOICEVOX の書き出し。fmt と data 以外のチャンクは読み飛ばす)。</summary>
    private static (int Rate, short[] Samples) ReadWav(string path)
    {
        using var r = new BinaryReader(File.OpenRead(path));
        if (new string(r.ReadChars(4)) != "RIFF") throw new InvalidDataException($"{path} は WAV ではありません。");
        r.ReadInt32();
        r.ReadChars(4);   // WAVE
        int rate = 0;
        while (r.BaseStream.Position < r.BaseStream.Length)
        {
            string chunk = new(r.ReadChars(4));
            int size = r.ReadInt32();
            if (chunk == "fmt ")
            {
                short format = r.ReadInt16(), channels = r.ReadInt16();
                rate = r.ReadInt32();
                r.ReadInt32();
                r.ReadInt16();
                short bits = r.ReadInt16();
                if (format != 1 || channels != 1 || bits != 16) throw new InvalidDataException($"{path} は 16bit モノラルの WAV ではありません。");
                r.BaseStream.Seek(size - 16, SeekOrigin.Current);
            }
            else if (chunk == "data")
            {
                var samples = new short[size / 2];
                for (int i = 0; i < samples.Length; i++) samples[i] = r.ReadInt16();
                return (rate, samples);
            }
            else
            {
                r.BaseStream.Seek(size + (size & 1), SeekOrigin.Current);
            }
        }
        throw new InvalidDataException($"{path} に音のデータがありません。");
    }

    private static void WriteWav(string path, int rate, short[] samples)
    {
        using var w = new BinaryWriter(File.Create(path));
        int dataSize = samples.Length * 2;
        w.Write("RIFF"u8);
        w.Write(36 + dataSize);
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(16);
        w.Write((short)1);      // PCM
        w.Write((short)1);      // モノラル
        w.Write(rate);
        w.Write(rate * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(dataSize);
        foreach (short x in samples) w.Write(x);
    }
}
