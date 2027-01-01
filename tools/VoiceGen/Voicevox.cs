// VOICEVOX で作った声を、アプリで鳴らすファイルに写す。
// - 掛け声(mahjong_effects/voice/{声})と役(mahjong_yaku_effects/voice/{声})→ wwwroot/sounds/voices/{Id}/(ずんだもん → zundamon、四国めたん あまあま → metan、春日部つむぎ → tsumugi)
// - 女の子の声: HerionImage/{名前}Voice(月城玲奈は RenaVoice。四国めたん)→ HeroineVoices の声のフォルダ(玲奈は wwwroot/sounds/voices/metan/rena/)。
//   ほかの子(MitsukiVoice・HiyoriVoice・MiuVoice)も、フォルダに声を置けば同じように写す(まだ無ければ飛ばす)
// 元のファイルは素材フォルダのまま変えず、前後の無音を削って、アプリで使う名前を付けて書き出す。
// 頭の無音(0.1〜0.4 秒)があると、演出の画像より声が遅れて聞こえ、役の掛け声は次の役に切り替わるときに途中で切れるため。
//
// 使い方(麻雀フォルダで): dotnet run --project tools/VoiceGen -- --voicevox

static class Voicevox
{
    // 掛け声(元のファイル名の最後の「_」より後ろ → 演出の名前)
    private static readonly (string Kana, string Id)[] Calls =
    [
        ("バトルスターート", "battle_start"), ("チーー", "chi"), ("カンッ", "kan"), ("ポンッ", "pon"),
        ("リーチ", "riichi"), ("ロンッ", "ron"), ("リュウキョク", "ryukyoku"), ("ツモッ", "tsumo"),
    ];

    // 差し替え版の名前の終わり(半角・全角のかっこ)
    private static readonly string[] Replacement = ["(差し替え版)", "（差し替え版）"];

    // まだ素材フォルダに無くてもよい声(無ければ飛ばす)
    private static readonly HashSet<string> Optional = ["nukidora"];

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
        // ドラと点数の区切りは、元の声に無かったので -- --voicevox-make で作った(VoicevoxMake.cs)
        ("ドラ", "dora"), ("アカドラ", "akadora"), ("ウラドラ", "uradora"),
        ("マンガン", "mangan"), ("ハネマン", "haneman"), ("バイマン", "baiman"), ("サンバイマン", "sanbaiman"),
        ("カゾエヤクマン", "kazoe_yakuman"), ("ヤクマン", "yakuman"), ("ダブルヤクマン", "double_yakuman"), ("トリプルヤクマン", "triple_yakuman"),
        // 3 人打ちの抜きドラ(用意してもらった声)
        ("ヌキドラ", "nukidora"),
    ];

    // 掛け声・役の声の種類(素材フォルダの中の、声ごとのフォルダ → wwwroot/sounds/voices/{Id})。
    // ここに足したら、アプリの VoiceSettings.All にも同じ Id で足す
    private static readonly (string Id, string CallDir, string YakuDir)[] Voices =
    [
        ("zundamon", "ずんだもん", "ずんだもん_あまあま"),
        ("metan", "四国めたん_あまあま（月城玲奈）", "四国めたん_あまあま（月城玲奈）"),
        ("tsumugi", "春日部つむぎ_ノーマル（天野ひより）", "春日部つむぎ_ノーマル（天野ひより）"),
        ("himari", "冥鳴ひまり_ノーマル（水無瀬冬華）", "冥鳴ひまり_ノーマル（水無瀬冬華）"),
        ("bii", "猫使ビィ_ノーマル（美優）", "猫使ビィ_ノーマル（美優）"),
    ];

    public static void Copy(string repoRoot, string soundsDir)
    {
        foreach (var (id, callDir, yakuDir) in Voices)
        {
            string outDir = Path.Combine(soundsDir, "voices", id);
            CopyAll(Path.Combine(repoRoot, "mahjong_effects", "voice", callDir), outDir, Calls);
            CopyAll(Path.Combine(repoRoot, "mahjong_yaku_effects", "voice", yakuDir), Path.Combine(outDir, "yaku"), Yaku);
        }
        CopyStamps(repoRoot, soundsDir);
        // 女の子ごとのオリジナルの声(声の枠ごとに、HerionImage/{名前}Voice から写す)
        foreach (var v in Mahjong.Web.Game.HeroineVoices.Slots)
        {
            string name = char.ToUpperInvariant(v.HeroineId[0]) + v.HeroineId[1..];
            // HerionImage/{名前}Voice と、HerionImage/{名前}/voice(用意してもらった声。こちらを優先する)から写す
            // 負けたとき・好感度 MAX で勝ったときの一言は HerionImage/{名前}Voice/勝敗ボイス に分けて置いてある
            string winLoseDir = Path.Combine(repoRoot, "HerionImage", name + "Voice", WinLoseFolder);
            string[] sources = new[] { Path.Combine(repoRoot, "HerionImage", name + "Voice"), winLoseDir, Path.Combine(repoRoot, "HerionImage", name, "voice") }
                .Where(d => Directory.Exists(d) && Directory.GetFiles(d, "*.wav").Length > 0).ToArray();
            if (sources.Length == 0)
            {
                Console.WriteLine($"HerionImage/{name}Voice に声がまだありません(飛ばします)。");
                continue;
            }
            // ずんだもんの用意してもらった声は、保管フォルダ mahjong_zundamon_route/voice_app/ にも置く
            if (v.HeroineId == "zundamon" && Directory.Exists(Path.Combine(repoRoot, "HerionImage", name, "voice")))
            {
                string store = Path.Combine(repoRoot, "mahjong_zundamon_route", "voice_app");
                Directory.CreateDirectory(store);
                foreach (string f in Directory.GetFiles(Path.Combine(repoRoot, "HerionImage", name, "voice"), "*.wav"))
                    File.Copy(f, Path.Combine(store, Path.GetFileName(f)), overwrite: true);
            }
            // 天野ひより(春日部つむぎ)・水無瀬 冬華(冥鳴ひまり)・未羽(猫使ビィ)の声(HerionImage/{名前}Voice)は、
            // 対応表も含めて保管フォルダ mahjong_{ID}_route/voice/ にも置く
            if (v.HeroineId is "hiyori" or "mitsuki" or "miu" && Directory.Exists(Path.Combine(repoRoot, "HerionImage", name + "Voice")))
            {
                string store = Path.Combine(repoRoot, $"mahjong_{v.HeroineId}_route", "voice");
                Directory.CreateDirectory(store);
                foreach (string f in Directory.GetFiles(Path.Combine(repoRoot, "HerionImage", name + "Voice")).Where(f => f.EndsWith(".wav") || f.EndsWith(".txt")))
                    File.Copy(f, Path.Combine(store, Path.GetFileName(f)), overwrite: true);
            }
            // 勝敗の一言の元の声(と対応表)は、保管フォルダ mahjong_win_lose_voice/{名前}/ にも置く
            if (Directory.Exists(winLoseDir))
            {
                string store = Path.Combine(repoRoot, "mahjong_win_lose_voice", name);
                Directory.CreateDirectory(store);
                foreach (string f in Directory.GetFiles(winLoseDir).Where(f => f.EndsWith(".wav") || f.EndsWith(".txt")))
                    File.Copy(f, Path.Combine(store, Path.GetFileName(f)), overwrite: true);
            }
            CopyHeroine(sources, Path.Combine(soundsDir, v.Folder.Replace('/', Path.DirectorySeparatorChar)["sounds/".Length..]), v.HeroineId);
            if (!v.Ready) Console.WriteLine($"{v.HeroineId} の声を写しました。HeroineVoices.cs の声の枠に名前・クレジットを入れて Ready を true にすると、管理者画面で選べます。");
        }
    }

    /// <summary>
    /// キャラクタースタンプの声(素材フォルダ stamp/{キャラ}/voice/ の、番号がスタンプの番号と同じもの)を、前後の無音を削って sounds/stamps/{ID}.wav に写す。
    /// 頭の無音があると、スタンプの絵が出てから声が遅れて聞こえるため。
    /// </summary>
    private static void CopyStamps(string repoRoot, string soundsDir)
    {
        string outDir = Path.Combine(soundsDir, "stamps");
        Directory.CreateDirectory(outDir);
        foreach (var stamp in Mahjong.Web.Game.Stamps.CharacterStamps)
        {
            var chara = Mahjong.Web.Game.Stamps.Characters.Single(c => c.Id == stamp.Character);
            string no = stamp.Id[(stamp.Id.LastIndexOf('_') + 1)..].PadLeft(3, '0');
            string dir = Path.Combine(repoRoot, "stamp", chara.Folder, "voice");
            string? source = Directory.Exists(dir) ? Directory.GetFiles(dir, no + "_*.wav").OrderBy(f => f, StringComparer.Ordinal).LastOrDefault() : null;
            if (source is null) { Console.WriteLine($"{stamp.Id} の声がありません(stamp/{chara.Folder}/voice/{no}_….wav)。"); continue; }
            var (rate, samples) = ReadWav(source);
            short[] trimmed = Trim(samples, rate);
            string path = Path.Combine(outDir, stamp.Id + ".wav");
            WriteWav(path, rate, trimmed);
            Console.WriteLine($"{path} ← {Path.GetFileName(source)} ({samples.Length / (double)rate:0.00} 秒 → {trimmed.Length / (double)rate:0.00} 秒)");
        }
    }

    /// <summary>
    /// 女の子のセリフの声を写す。元のファイル名には VOICEVOX がセリフの書き出しを入れる(「001_四国めたん(あまあま)_「はじめまして、月….wav」)ので、
    /// それを Heroine.cs のセリフ(自己紹介・選んだとき・ハートの一言・負けたとき・告白)の書き出しと照らし合わせて、どのセリフの声かを決める。
    /// 書き出しがいちばん長く一致するセリフにする(読み方をかなで入れ直したものも、途中まで一致すれば同じセリフ)。
    /// 同じセリフの声が 2 つ以上あるときは、番号の大きい方(あとで作った方)を使う。
    /// </summary>
    private static void CopyHeroine(string[] sourceDirs, string outDir, string heroineId)
    {
        var heroine = Mahjong.Web.Game.HeroineCatalog.Find(heroineId) ?? throw new ArgumentException($"{heroineId} という女の子はいません。");
        var lines = new List<(string Text, string Id)> { (heroine.SelfIntro, "intro"), (heroine.SelectLine, "select") };
        lines.AddRange(heroine.Reactions.Select((t, i) => (t, $"reaction_{i + 1}")));
        lines.AddRange(heroine.LossLines.Select((t, i) => (t, $"loss_{i + 1}")));
        lines.AddRange(heroine.MaxWinLines.Select((t, i) => (t, $"win_{i + 1}")));
        lines.AddRange(heroine.ConfessionLines.Select((t, i) => (t, $"confession_{i + 1}")));

        // 後ろのフォルダほど優先する(同じセリフの声があれば、後ろのフォルダの番号の大きい方を使う)
        var files = sourceDirs.SelectMany(d => Directory.GetFiles(d, "*.wav").OrderBy(f => Path.GetFileName(f), StringComparer.Ordinal)).ToArray();
        // ファイルごとに、書き出しがいちばん長く一致するセリフを決める(読み方をかなで入れ直したもの、
        // 「はじめまして、つきしろ…」と「はじめまして、月城…」なども、途中まで一致すれば同じセリフとみなす)
        var matched = files
            .Select(f => (File: f, Best: lines.Select(l => (l.Id, Length: CommonPrefix(Normalize(l.Text), LineHead(f))))
                .MaxBy(x => x.Length)))
            .Where(x => x.Best.Length >= MinMatch)
            .ToArray();
        foreach (var f in files.Except(matched.Select(m => m.File)))
            Console.WriteLine($"{Path.GetFileName(f)} は、どのセリフの声か分かりません(使いません)。");
        Directory.CreateDirectory(outDir);
        // 対応表(VoicevoxMake.LineMapName。声と中身を比べて決めたもの)に書いてあるセリフは、それをいちばん優先する
        // (対応表の文は ？ ！ が全角のことがあるので、全角と半角の違いをなくして比べる)
        var lineMap = new Dictionary<string, string>();
        foreach (var (key, path) in VoicevoxMake.ReadLineMap(sourceDirs)) lineMap[Normalize(key)] = path;
        foreach (var (text, id) in lines)
        {
            string? source = lineMap.TryGetValue(Normalize(text), out var mapped) && File.Exists(mapped) ? mapped : matched.LastOrDefault(m => m.Best.Id == id).File;
            if (source is null)
            {
                Console.WriteLine($"{heroine.Name}の「{text[..Math.Min(12, text.Length)]}…」({id})の声がありません(前に写した声があれば、それがそのまま残ります)。");
                continue;
            }
            var (rate, samples) = ReadWav(source);
            short[] trimmed = Trim(samples, rate);
            string path = Path.Combine(outDir, id + ".wav");
            WriteWav(path, rate, trimmed);
            Console.WriteLine($"{path} ← {Path.GetFileName(source)} ({samples.Length / (double)rate:0.00} 秒 → {trimmed.Length / (double)rate:0.00} 秒)");
        }
    }

    /// <summary>負けたとき・好感度 MAX で勝ったときの一言の声を置くフォルダ(HerionImage/{名前}Voice の中)。</summary>
    public const string WinLoseFolder = "勝敗ボイス";

    /// <summary>この文字数以上、書き出しが一致したら同じセリフとみなす。</summary>
    private const int MinMatch = 5;

    private static int CommonPrefix(string a, string b)
    {
        int n = 0;
        while (n < a.Length && n < b.Length && a[n] == b[n]) n++;
        return n;
    }

    /// <summary>ファイル名に入っているセリフの書き出し(「 と 最後の … を除く)。</summary>
    private static string LineHead(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        string head = name[(name.LastIndexOf('_') + 1)..].TrimStart('「').TrimEnd('…');
        return Normalize(head);
    }

    /// <summary>全角と半角の違い(? と ？ など。ファイル名には ? を使えないため全角になる)をなくす。</summary>
    private static string Normalize(string s) => s.Replace('？', '?').Replace('！', '!').Replace('　', ' ').Replace('（', '(').Replace('）', ')');

    private static void CopyAll(string sourceDir, string outDir, (string Kana, string Id)[] names)
    {
        Directory.CreateDirectory(outDir);
        var files = Directory.GetFiles(sourceDir, "*.wav");
        foreach (var (kana, id) in names)
        {
            // 差し替え版(「…_バトルスターート(差し替え版).wav」)があれば、そちらを使う(元のファイルが壊れて読めないときなど)
            string? source = files.FirstOrDefault(f => Replacement.Any(r => Path.GetFileNameWithoutExtension(f).EndsWith("_" + kana + r)))
                ?? files.SingleOrDefault(f => Path.GetFileNameWithoutExtension(f).EndsWith("_" + kana));
            if (source is null && Optional.Contains(id))
            {
                Console.WriteLine($"{sourceDir} に「{kana}」の声がまだありません(飛ばします)。");
                continue;
            }
            if (source is null) throw new FileNotFoundException($"{sourceDir} に「{kana}」の声がありません。");
            (int rate, short[] samples) wav;
            try { wav = ReadWav(source); }
            catch (IOException e)
            {
                // ディスクの上でファイルが壊れているときなど。ほかの声は写し、前に写した声があればそのまま残す
                Console.WriteLine($"{Path.GetFileName(source)} を読めません(飛ばします。書き出し直してください): {e.Message}");
                continue;
            }
            var (rate, samples) = wav;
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
