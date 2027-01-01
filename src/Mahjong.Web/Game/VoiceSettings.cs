namespace Mahjong.Web.Game;

/// <summary>
/// 掛け声(バトルスタート・チー・ポン・カン・リーチ・ロン・ツモ・流局)と、和了したときの役の掛け声の声の種類。
/// 管理者画面で選ぶと、発行する URL の設定の voice= に入る。
/// </summary>
/// <param name="Id">URL の voice= に書く値。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="Folder">音声のフォルダ(wwwroot からの相対パス)。ファイル名は演出の名前と同じ({名前}.wav)。</param>
/// <param name="Credit">画面に出すクレジット(音声ソフトの利用規約で表記が要るもの。要らなければ null)。</param>
/// <param name="YakuIds">
/// この声で用意してある役の掛け声({Folder}/yaku/{ID}.wav の ID)。null なら役は標準の掛け声(sounds/yaku/)を使う。
/// 用意していない役(ドラや満貫などの区切り)は、標準の掛け声で鳴らす。
/// </param>
/// <param name="YakuMs">役 1 つを見せる時間の下限(ミリ秒)。役の声が長い声では、声が途中で切れないよう延ばす(0 なら標準のまま)。</param>
/// <param name="MissingCalls">この声でまだ用意できていない掛け声(演出の名前)。標準の声(sounds/)で鳴らす。</param>
public sealed record VoiceStyle(string Id, string Name, string Folder, string? Credit = null, IReadOnlySet<string>? YakuIds = null, int YakuMs = 0,
    IReadOnlySet<string>? MissingCalls = null);

public static class VoiceSettings
{
    // 次の 2 つは All より先に書く(静的フィールドは書いた順に作られるため)

    /// <summary>「ヤクハイ」と読む役(白・發・中・自風牌・場風牌)。</summary>
    private static readonly HashSet<string> YakuhaiIds = ["haku", "hatsu", "chun", "jikaze", "bakaze"];

    /// <summary>ずんだもん・四国めたん・春日部つむぎで用意してある役の掛け声(すべての役・ドラ・満貫〜トリプル役満の区切り。ここに無い役は標準の声で読む)。</summary>
    private static readonly HashSet<string> ZundamonYaku =
    [
        "riichi", "ippatsu", "menzen_tsumo", "yakuhai", "tanyao", "pinfu", "iipeikou", "rinshan", "chankan", "haitei", "houtei",
        "double_riichi", "sanshoku", "ittsu", "chanta", "chiitoitsu", "toitoi", "sanankou", "sanshoku_doukou", "sankantsu",
        "honroutou", "shousangen", "honitsu", "ryanpeikou", "junchan", "chinitsu",
        "kokushi", "suuankou", "daisangen", "tsuuiisou", "ryuuiisou", "chinroutou", "chuuren", "shousuushii", "daisuushii",
        "suukantsu", "tenhou", "chiihou", "nagashi_mangan",
        // ドラと点数の区切りは元の声に無かったので、同じずんだもん(あまあま)で作った(tools/VoiceGen -- --voicevox-make)
        "dora", "akadora", "uradora",
        "mangan", "haneman", "baiman", "sanbaiman", "kazoe_yakuman", "yakuman", "double_yakuman", "triple_yakuman",
        // 3 人打ちの抜きドラ(用意してもらった声。mahjong_yaku_effects/voice/051_…_ヌキドラ.wav)
        "nukidora",
    ];

    /// <summary>選べる声(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<VoiceStyle> All =
    [
        new("standard", "標準", "sounds"),
        // mahjong_effects/voice の音声(VOICEVOX のずんだもん)。利用規約により「VOICEVOX:ずんだもん」と表記する
        // 役の掛け声は mahjong_yaku_effects/voice(ずんだもん あまあま)。役牌(白・發・中・自風・場風)は「ヤクハイ」1 つで読む
        // 役の声は最長 1.3 秒ほど(メンゼンチンツモ)あるので、役 1 つを 1.45 秒見せる
        // 元のファイルは tools/VoiceGen -- --voicevox で前後の無音を削って写す
        new("zundamon", "ずんだもん", "sounds/voices/zundamon", "VOICEVOX:ずんだもん", ZundamonYaku, YakuMs: 1450),
        // 四国めたん(あまあま。月城玲奈の声)。素材は mahjong_effects/voice・mahjong_yaku_effects/voice の「四国めたん_あまあま(月城玲奈)」。
        // 役はずんだもんと同じくすべてそろっている(最長 1.2 秒ほど)。バトルスタートは元のファイルが壊れて読めないので、差し替え版(…_バトルスターート(差し替え版).wav)を使う
        new("metan", "四国めたん あまあま(月城玲奈)", "sounds/voices/metan", "VOICEVOX:四国めたん", ZundamonYaku, YakuMs: 1450),
        // 春日部つむぎ(ノーマル。天野ひよりの声)。素材は mahjong_effects/voice・mahjong_yaku_effects/voice の「春日部つむぎ_ノーマル(天野ひより)」。
        // 役はすべてそろっている(最長 1.1 秒ほど)
        new("tsumugi", "春日部つむぎ(天野ひより)", "sounds/voices/tsumugi", "VOICEVOX:春日部つむぎ", ZundamonYaku, YakuMs: 1450),
        // 冥鳴ひまり(ノーマル。水無瀬 冬華の声)。素材は mahjong_effects/voice・mahjong_yaku_effects/voice の「冥鳴ひまり_ノーマル(水無瀬冬華)」
        new("himari", "冥鳴ひまり(水無瀬冬華)", "sounds/voices/himari", "VOICEVOX:冥鳴ひまり", ZundamonYaku, YakuMs: 1450),
        // 猫使ビィ(ノーマル。未羽(妹)の声)。素材は mahjong_effects/voice・mahjong_yaku_effects/voice の「猫使ビィ_ノーマル(美優)」(フォルダ名は前の表記のまま)
        new("bii", "猫使ビィ(未羽)", "sounds/voices/bii", "VOICEVOX:猫使ビィ", ZundamonYaku, YakuMs: 1450),
    ];

    /// <summary>標準の声(Windows の音声合成で作ったもの。URL では voice=standard と書く)。</summary>
    public static VoiceStyle Standard => All[0];

    /// <summary>
    /// URL で指定がないときの声。オリジナルの声(ずんだもん)を既定にする
    /// (標準の声にしたい URL には voice=standard を付ける)。
    /// </summary>
    public static VoiceStyle Default => All.First(v => v.Id == "zundamon");

    /// <summary>URL の voice= の値から声を決める(指定なし・知らない値なら既定の声)。</summary>
    public static VoiceStyle Parse(string? value) =>
        All.FirstOrDefault(v => string.Equals(v.Id, value, StringComparison.OrdinalIgnoreCase)) ?? Default;

    public static bool IsDefault(VoiceStyle voice) => voice.Id == Default.Id;

    /// <summary>
    /// 役の読み上げの声。URL の yvoice= があればその声、無ければ掛け声と同じ声
    /// (役の声を別に選べるようにする前に発行した URL は、掛け声と同じ声のままにするため)。
    /// </summary>
    public static VoiceStyle ParseYaku(string? yakuValue, VoiceStyle callVoice) =>
        string.IsNullOrWhiteSpace(yakuValue) ? callVoice : Parse(yakuValue);

    /// <summary>演出の掛け声のファイル。</summary>
    public static string SoundOf(VoiceStyle voice, string effectName) =>
        $"{(voice.MissingCalls?.Contains(effectName) == true ? Standard.Folder : voice.Folder)}/{effectName}.wav";

    /// <summary>役の掛け声のファイル。その声で用意していない役は標準の掛け声にする。</summary>
    public static string YakuSoundOf(VoiceStyle voice, YakuEffect yaku)
    {
        string id = YakuhaiIds.Contains(yaku.Id) ? "yakuhai" : yaku.Id;
        return voice.YakuIds?.Contains(id) == true ? $"{voice.Folder}/yaku/{id}.wav" : yaku.Voice;
    }

}
