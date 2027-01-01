namespace Mahjong.Web.Game;

/// <summary>
/// ヒロインの声の種類(標準の声の代わりに使える声)。管理者画面で女の子ごとに選ぶと、発行する URL の設定の hvoice= に入る。
/// 標準の声(Windows の音声合成。sounds/heroine/・sounds/confession/)はここには入れず、選んでいないときに使う。
/// </summary>
/// <param name="Id">URL の hvoice= に書く値(女の子の ID と組にする。例: rena:metan)。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="HeroineId">この声で話す女の子。</param>
/// <param name="Folder">
/// 音声のフォルダ(wwwroot からの相対パス)。自己紹介 intro.wav・選んだとき select.wav・
/// ハートが増えたときの一言 reaction_{1〜5}.wav・負けたときの一言 loss_{1〜}.wav・好感度 MAX で勝ったときの一言 win_{1〜}.wav・
/// 告白 confession_{1〜}.wav を置く。
/// </param>
/// <param name="Credit">画面に出すクレジット(音声ソフトの利用規約で表記が要る。要らない声・まだ用意していない声は null)。</param>
/// <param name="Ready">
/// 音声を用意してあるか。false の声は管理者画面に「準備中」として押せないボタンで出すだけで、URL でも選べない。
/// 音声を用意したら、ファイルを HerionImage/{名前}Voice に置いて tools/VoiceGen -- --voicevox で写し、名前・クレジットを入れて true にする。
/// </param>
public sealed record HeroineVoice(string Id, string Name, string HeroineId, string Folder, string? Credit, bool Ready = true)
{
    public string Intro => $"{Folder}/intro.wav";

    public string Select => $"{Folder}/select.wav";

    /// <summary>ハートが <paramref name="hearts"/> 個になったときの一言。</summary>
    public string Reaction(int hearts) => $"{Folder}/reaction_{Math.Clamp(hearts, 1, Heroine.MaxHearts)}.wav";

    /// <summary>先輩(自分)以外が和了したときの一言(<see cref="Heroine.LossLines"/> の <paramref name="index"/> 番目。0 から)。</summary>
    public string Loss(int index) => $"{Folder}/loss_{index + 1}.wav";

    /// <summary>好感度 MAX で先輩(自分)が和了したときの一言(<see cref="Heroine.MaxWinLines"/> の <paramref name="index"/> 番目。0 から)。</summary>
    public string MaxWin(int index) => $"{Folder}/win_{index + 1}.wav";

    /// <summary>告白のセリフ(<paramref name="index"/> は 0 から)。</summary>
    public string Confession(int index) => $"{Folder}/confession_{index + 1}.wav";
}

public static class HeroineVoices
{
    /// <summary>
    /// 声の一覧(まだ用意していない声 Ready = false も入る。管理者画面には女の子の順 HeroineCatalog.DisplayOrder で並べる)。
    /// どの女の子にもオリジナルの声の枠を 1 つずつ置いておき、音声ができたらすぐ差し替えられるようにする。
    /// </summary>
    public static readonly IReadOnlyList<HeroineVoice> Slots =
    [
        .. new HeroineVoice[]
        {
        // HerionImage/RenaVoice の音声(VOICEVOX の四国めたん あまあま)。利用規約により「VOICEVOX:四国めたん」と表記する。
        // 元のファイルは tools/VoiceGen -- --voicevox で前後の無音を削って写す
        new("metan", "四国めたん", "rena", "sounds/voices/metan/rena", "VOICEVOX:四国めたん"),
        // HerionImage/MitsukiVoice の音声(VOICEVOX の冥鳴ひまり ノーマル。水無瀬 冬華の声)。利用規約により「VOICEVOX:冥鳴ひまり」と表記する
        new("himari", "冥鳴ひまり", "mitsuki", "sounds/voices/himari/mitsuki", "VOICEVOX:冥鳴ひまり"),
        // HerionImage/HiyoriVoice の音声(VOICEVOX の春日部つむぎ ノーマル)。利用規約により「VOICEVOX:春日部つむぎ」と表記する
        new("tsumugi", "春日部つむぎ", "hiyori", "sounds/voices/tsumugi/hiyori", "VOICEVOX:春日部つむぎ"),
        // HerionImage/MiuVoice の音声(VOICEVOX の猫使ビィ ノーマル。未羽(妹)の声)。利用規約により「VOICEVOX:猫使ビィ」と表記する
        new("bii", "猫使ビィ", "miu", "sounds/voices/bii/miu", "VOICEVOX:猫使ビィ"),
        // ゲストのずんだもん(VOICEVOX のずんだもん ノーマル。tools/VoiceGen -- --voicevox-heroine zundamon で HerionImage/ZundamonVoice に作り、-- --voicevox で写す)
        new("zundamon", "ずんだもん", "zundamon", "sounds/voices/zundamon/zundamon", "VOICEVOX:ずんだもん"),
        }.OrderBy(v => HeroineCatalog.OrderOf(v.HeroineId)),
    ];

    /// <summary>選べる声(音声を用意してある声だけ)。</summary>
    public static IReadOnlyList<HeroineVoice> All => Slots.Where(v => v.Ready).ToArray();

    /// <summary>その女の子で選べる声(音声を用意してある声だけ。標準の声は入らない)。</summary>
    public static IReadOnlyList<HeroineVoice> For(string heroineId) => All.Where(v => v.HeroineId == heroineId).ToArray();

    /// <summary>その女の子の声の枠(管理者画面に出す。まだ用意していない声も入る)。</summary>
    public static IReadOnlyList<HeroineVoice> SlotsFor(string heroineId) => Slots.Where(v => v.HeroineId == heroineId).ToArray();

    /// <summary>標準の声を選んだことを URL に書くときの名前(rena:standard)。</summary>
    public const string StandardId = "standard";

    /// <summary>
    /// URL で指定がないときのその女の子の声。オリジナルの声(四国めたん など)があればその声、無ければ null(標準の声)。
    /// </summary>
    public static HeroineVoice? DefaultFor(string heroineId) => For(heroineId).FirstOrDefault();

    /// <summary>
    /// URL の hvoice= の値(rena:metan,…)から、女の子ごとの声を読む。書いていない子は既定の声(<see cref="DefaultFor"/>)、
    /// rena:standard のように standard と書いた子は標準の声(結果に入れない)。知らない女の子・声は無視する。
    /// 結果には、標準以外の声を使う子だけが入る。
    /// </summary>
    public static IReadOnlyDictionary<string, HeroineVoice> Parse(string? value)
    {
        var result = new Dictionary<string, HeroineVoice>();
        foreach (var h in HeroineCatalog.All)
            if (DefaultFor(h.Id) is { } d) result[h.Id] = d;
        foreach (var part in (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (kv.Length != 2 || HeroineCatalog.Find(kv[0]) is not { } h) continue;
            if (string.Equals(kv[1], StandardId, StringComparison.OrdinalIgnoreCase)) result.Remove(h.Id);
            else if (All.FirstOrDefault(v => v.HeroineId == h.Id && string.Equals(v.Id, kv[1], StringComparison.OrdinalIgnoreCase)) is { } voice)
                result[h.Id] = voice;
        }
        return result;
    }

    /// <summary>
    /// 女の子ごとの声を URL の hvoice= の値にする(紹介の順に並べる)。既定の声と同じ子は入れず、
    /// 既定と違う子だけを入れる(標準の声にした子は rena:standard)。
    /// </summary>
    public static string ToQuery(IReadOnlyDictionary<string, HeroineVoice>? voices) =>
        voices is null ? "" : string.Join(",", HeroineCatalog.All
            .Where(h => For(h.Id).Count > 0)
            .Select(h => (h.Id, Voice: voices.TryGetValue(h.Id, out var v) && v.HeroineId == h.Id ? v : null))
            .Where(x => x.Voice?.Id != DefaultFor(x.Id)?.Id)
            .Select(x => $"{x.Id}:{x.Voice?.Id ?? StandardId}"));
}
