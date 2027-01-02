namespace Mahjong.Web.Game;

/// <summary>
/// 対局中に出せるスタンプ 1 つ。画像は images/stamps/{Id}.png。
/// - 文字のスタンプ: 文字だけの仮の画像(tools/EffectGen -- --stamps で作り、素材フォルダ mahjong_stamps/ にも置く)。ふだんは使える(管理者画面で使えなくできる。URL の tstamp=0)
/// - キャラクタースタンプ: 素材フォルダ stamp/{キャラ}/ の絵と声(tools/EffectGen -- --stamps で写す)。管理者画面で 1 つずつ使えるようにする(URL の stamps=)
/// </summary>
/// <param name="Id">スタンプの ID(対戦サーバーに送る。英小文字・数字・_ だけ)。</param>
/// <param name="Text">スタンプの文字(画像の代わりの説明にも使う)。</param>
/// <param name="Color">文字のスタンプの縁と文字の色(#rrggbb)。</param>
/// <param name="Character">キャラクタースタンプのキャラの ID(<see cref="Stamps.Characters"/>)。文字のスタンプは null。</param>
public sealed record Stamp(string Id, string Text, string Color, string? Character = null)
{
    public string Image => $"images/stamps/{Id}.png";

    /// <summary>出したときに鳴らす声(キャラクタースタンプだけ)。</summary>
    public string? Voice => Character is null ? null : $"sounds/stamps/{Id}.wav";

    public bool IsCharacter => Character is not null;
}

/// <summary>キャラクタースタンプのキャラ。</summary>
/// <param name="Id">ID(スタンプの ID の頭。素材フォルダの画像の名前の頭にもなる)。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="Folder">素材フォルダ stamp/ の中のフォルダの名前。</param>
/// <param name="Credit">声のクレジット(VOICEVOX の利用規約による表記)。</param>
public sealed record StampCharacter(string Id, string Name, string Folder, string Credit);

public static class Stamps
{
    /// <summary>スタンプを出しておく時間(ミリ秒)。app.css の .seat-stamp のアニメーションと合わせる。</summary>
    public const int ShowMs = 3000;

    /// <summary>続けて出せるまでの間(ミリ秒)。連打で画面を埋めないようにする。対戦サーバーも同じ間で断る(BattleTiming.StampCooldownMs)。</summary>
    public const int CooldownMs = 4000;

    /// <summary>URL のキー(使えるキャラクタースタンプ。stamps=rena_1,zundamon_2)。</summary>
    public const string Key = "stamps";

    /// <summary>URL のキー(吹き出しのスタンプ=文字のスタンプを使わせないときだけ tstamp=0 を付ける。付いていなければ使える)。</summary>
    public const string TextKey = "tstamp";

    /// <summary>URL の tstamp= の値から、文字のスタンプを使えるかを読む("0" のときだけ使えない)。</summary>
    public static bool ParseTextOn(string? value) => value?.Trim() != "0";

    /// <summary>キャラクタースタンプのキャラ(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<StampCharacter> Characters =
    [
        // 並びは HeroineCatalog.DisplayOrder と同じ(ずんだもん → 天野 ひより → 月城 玲奈 → 水無瀬 冬華 → 未羽)
        new("zundamon", "ずんだもん", "Zundamon", "VOICEVOX:ずんだもん"),
        new("hiyori", "天野 ひより", "Hiyori", "VOICEVOX:春日部つむぎ"),
        new("rena", "月城 玲奈", "Rena", "VOICEVOX:四国めたん"),
        // 水無瀬 冬華(ID mitsuki)。絵は tools/ImagePrep -- --fuyuka が HerionImage/HuyukaMinase のコマから作る(文言は stamp/Mitsuki/スタンプの文言.txt)
        new("mitsuki", "水無瀬 冬華", "Mitsuki", "VOICEVOX:冥鳴ひまり"),
        // 未羽(妹)(ID miu)。絵は tools/ImagePrep -- --miu が HerionImage/Miu_imouto のコマから作る(文言は stamp/Miu/スタンプの文言.txt)
        new("miu", "未羽（妹）", "Miu", "VOICEVOX:猫使ビィ"),
    ];

    /// <summary>すべてのスタンプ(キャラクタースタンプ → 文字のスタンプの順。パレットもこの順に並べる)。</summary>
    public static readonly IReadOnlyList<Stamp> All =
    [
        // キャラクタースタンプ(stamp/{Folder}/{キャラ}_stamp_{番号}.png と、voice/ の番号の同じ声)
        new("zundamon_1", "こんにちは。ずんだもんなのだ！", "#5cbf3a", "zundamon"),
        new("zundamon_2", "これは美味しいのだ！", "#5cbf3a", "zundamon"),
        new("hiyori_1", "やったー！写真撮ろう！", "#b5673a", "hiyori"),
        new("hiyori_2", "ねえねえ、一緒に帰ろ？", "#b5673a", "hiyori"),
        new("hiyori_3", "ちょっと妬いちゃうな……", "#b5673a", "hiyori"),
        new("hiyori_4", "私たち、お似合いだと思わない？", "#b5673a", "hiyori"),
        new("rena_1", "ほんとっ分かりやすいですよね！", "#8e5bb5", "rena"),
        new("rena_2", "私も本物が欲しくなったんです！", "#8e5bb5", "rena"),
        new("mitsuki_1", "受けて立つわ！", "#3a4f96", "mitsuki"),
        new("mitsuki_2", "……やるじゃない。", "#3a4f96", "mitsuki"),
        new("mitsuki_3", "勘違いしないで。", "#3a4f96", "mitsuki"),
        new("mitsuki_4", "次は、負けないわよ。", "#3a4f96", "mitsuki"),
        new("miu_1", "お兄ちゃん、がんばって！", "#c2528a", "miu"),
        new("miu_2", "えへへ、やったぁ……！", "#c2528a", "miu"),
        new("miu_3", "むぅ……未羽もいるのに。", "#c2528a", "miu"),
        new("miu_4", "お兄ちゃん、ありがとう。", "#c2528a", "miu"),
        // 文字のスタンプ
        new("hello", "よろしく！", "#4fa3e0"),
        new("nice", "ナイス！", "#f0a030"),
        new("thanks", "ありがとう", "#5cbf6a"),
        new("sorry", "ごめんね", "#9a7fd1"),
        new("yay", "やったー！", "#e8607a"),
        new("oops", "えぇ…", "#7f8fa6"),
        new("fight", "がんばる！", "#e2553a"),
        new("gg", "おつかれさま", "#3fb0a8"),
    ];

    public static IReadOnlyList<Stamp> TextStamps => All.Where(s => !s.IsCharacter).ToArray();

    public static IReadOnlyList<Stamp> CharacterStamps => All.Where(s => s.IsCharacter).ToArray();

    /// <summary>ID からスタンプを探す(知らない ID なら null)。</summary>
    public static Stamp? Find(string? id) => All.FirstOrDefault(s => s.Id == id);

    /// <summary>
    /// URL の stamps= の値から、使えるキャラクタースタンプの ID を読む(知らない ID は捨てる)。
    /// 付いていなければキャラクタースタンプは使えない(管理者画面で使えるようにしたものだけ出す)。
    /// </summary>
    public static IReadOnlySet<string> ParseAllowed(string? value) =>
        (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(id => Find(id) is { IsCharacter: true })
            .ToHashSet();

    /// <summary>使えるキャラクタースタンプを URL の値にする(並びは <see cref="All"/> の順。1 つも無ければ空)。</summary>
    public static string ToQuery(IEnumerable<string>? allowed)
    {
        var set = allowed?.ToHashSet() ?? [];
        return string.Join(",", CharacterStamps.Where(s => set.Contains(s.Id)).Select(s => s.Id));
    }

    /// <summary>パレットに並べるスタンプ(使えるキャラクタースタンプと、文字のスタンプ)。</summary>
    public static IReadOnlyList<Stamp> Palette(IReadOnlySet<string> allowedCharacterStamps) =>
        All.Where(s => !s.IsCharacter || allowedCharacterStamps.Contains(s.Id)).ToArray();

    /// <summary>キャラクタースタンプの ID の並びから、知っているキャラクタースタンプの ID だけを残す(並びは <see cref="All"/> の順)。</summary>
    public static IReadOnlyList<string> KnownCharacterIds(IEnumerable<string>? ids)
    {
        var set = ids?.ToHashSet() ?? [];
        return CharacterStamps.Where(s => set.Contains(s.Id)).Select(s => s.Id).ToArray();
    }
}
