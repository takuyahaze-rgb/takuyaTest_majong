using System.Collections.Specialized;

namespace Mahjong.Web.Game;

/// <summary>BGM 1 曲。<paramref name="File"/> が null なら「なし」(流さない)。</summary>
/// <param name="Id">URL の設定(bgm= など)に入れる名前。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="File">曲のファイル(wwwroot からの相対パス)。曲の最後まで流れたら最初に戻って繰り返す。</param>
public sealed record BgmTrack(string Id, string Name, string? File);

/// <summary>BGM を流す場面。</summary>
public enum BgmScene
{
    /// <summary>対局中。</summary>
    Game,
    /// <summary>計算画面(局の結果・終局の点数を見せている間)。</summary>
    Result,
    /// <summary>URL を開いたときのモード選択画面。</summary>
    ModeSelect,
    /// <summary>ヒロインモードのメイン画面(女の子を選ぶ画面)。</summary>
    HeroineHome,
}

/// <summary>場面ごとの設定。<paramref name="Key"/> は URL の設定の名前、<paramref name="DefaultId"/> は既定の曲(その場面のオリジナルの曲)。</summary>
public sealed record BgmSceneInfo(BgmScene Scene, string Key, string Name, string Description, string DefaultId);

/// <summary>
/// 場面ごとの BGM の選び方。管理者画面で選ぶと、URL の設定(対局 bgm=・計算画面 cbgm=・モード選択画面 mbgm=・ヒロインのメイン画面 hbgm=)に入る。
/// 既定はその場面のオリジナルの曲で、既定と同じなら付けない。「なし」は none と書く。指定なし・知らない値は既定の曲。
/// 曲を増やすときは、曲を <c>wwwroot/sounds/bgm/</c> に置いて <see cref="All"/> に 1 行足す(どの場面でも選べる)。
/// </summary>
public static class BgmSettings
{
    /// <summary>BGM なし(URL では none)。</summary>
    public static readonly BgmTrack None = new("none", "なし", null);

    /// <summary>選べる曲(管理者画面に並べる順)。元の曲は素材フォルダ BGM/ の場面ごとのフォルダにある。</summary>
    public static readonly IReadOnlyList<BgmTrack> All =
    [
        None,
        new("kimidake", "君だけの風景", "sounds/bgm/kimidake_no_fukei.mp3"),        // BGM/Battle
        new("sunrise", "Sunrise", "sounds/bgm/sunrise.mp3"),                        // BGM/Calculation
        new("orion", "マフラーとオリオン", "sounds/bgm/muffler_to_orion.mp3"),       // BGM/ModeChoice
        new("yoake", "夜が明けたら", "sounds/bgm/yoru_ga_aketara.mp3"),              // BGM/Herion
        new("margaret", "マーガレットを見つめて", "sounds/bgm/margaret_wo_mitsumete.mp3"),   // BGM/LoveScene/Rena(玲奈の告白の場面)
    ];

    /// <summary>場面(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<BgmSceneInfo> Scenes =
    [
        new(BgmScene.Game, "bgm", "対局", "対局中に流す曲", "kimidake"),
        new(BgmScene.Result, "cbgm", "計算画面", "局の結果(点数の計算)と、終局の点数を見せている間に流す曲。次の局が始まると対局の曲に戻る", "sunrise"),
        new(BgmScene.ModeSelect, "mbgm", "モード選択", "URL を開いたときのモード選択画面で流す曲(遊べるモードが 2 つ以上のとき)", "orion"),
        new(BgmScene.HeroineHome, "hbgm", "ヒロイン", "ヒロインモードのメイン画面(女の子を選ぶ画面)で流す曲", "yoake"),
    ];

    public static BgmSceneInfo Info(BgmScene scene) => Scenes.First(s => s.Scene == scene);

    /// <summary>その場面の既定の曲(オリジナルの曲)。</summary>
    public static BgmTrack Default(BgmScene scene) => Find(Info(scene).DefaultId) ?? None;

    /// <summary>どの場面も既定の曲。</summary>
    public static IReadOnlyDictionary<BgmScene, BgmTrack> Defaults => Scenes.ToDictionary(s => s.Scene, s => Default(s.Scene));

    public static BgmTrack? Find(string? id) =>
        All.FirstOrDefault(t => string.Equals(t.Id, id?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>URL の設定の値から、その場面の曲を決める(指定なし・知らない値は既定の曲、none はなし)。</summary>
    public static BgmTrack Parse(BgmScene scene, string? value) => Find(value) ?? Default(scene);

    /// <summary>URL の設定から、すべての場面の曲を読む。</summary>
    public static IReadOnlyDictionary<BgmScene, BgmTrack> ParseAll(NameValueCollection query) =>
        Scenes.ToDictionary(s => s.Scene, s => Parse(s.Scene, query[s.Key]));

    /// <summary>URL に入れる値(既定の曲と同じなら null で、付けない)。</summary>
    public static string? ToQueryValue(BgmScene scene, BgmTrack track) => track.Id == Default(scene).Id ? null : track.Id;

    /// <summary>なし(流さない)か。</summary>
    public static bool IsNone(BgmTrack track) => track.File is null;
}

/// <summary>管理者画面・URL 管理画面で、BGM の場面を並べる。</summary>
public static class BgmSceneUi
{
    /// <summary>その遊べるモードで使う場面(モード選択画面はモードが 2 つ以上、ヒロインのメイン画面はヒロインモードがあるときだけ)。</summary>
    public static IEnumerable<BgmSceneInfo> ScenesFor(IReadOnlyCollection<GameMode> modes) =>
        BgmSettings.Scenes.Where(s => s.Scene switch
        {
            BgmScene.ModeSelect => modes.Count > 1,
            BgmScene.HeroineHome => modes.Contains(GameMode.Heroine),
            _ => true,
        });
}

/// <summary>
/// 女の子ごとの告白の場面の BGM。管理者画面・URL 管理画面で選ぶと、URL の設定 lbgm=rena:none,mitsuki:margaret のように入る。
/// 既定はその子のオリジナルの曲(玲奈は「マーガレットを見つめて」。曲を用意していない子はなし)で、既定と同じ子は付けない。
/// 書いていない子・知らない曲は既定の曲。曲はどの子にも <see cref="BgmSettings.All"/> から選べる。
/// </summary>
public static class LoveBgm
{
    /// <summary>URL の設定の名前。</summary>
    public const string Key = "lbgm";

    /// <summary>女の子ごとのオリジナルの曲(ここに無い子の既定はなし)。元の曲は素材フォルダ BGM/LoveScene/(女の子)/ にある。</summary>
    private static readonly IReadOnlyDictionary<string, string> DefaultIds = new Dictionary<string, string>
    {
        ["rena"] = "margaret",   // BGM/LoveScene/Rena
    };

    /// <summary>その女の子の既定の曲(オリジナルの曲。無ければなし)。</summary>
    public static BgmTrack Default(string heroineId) =>
        DefaultIds.TryGetValue(heroineId, out var id) ? BgmSettings.Find(id) ?? BgmSettings.None : BgmSettings.None;

    /// <summary>
    /// URL の lbgm= の値から、女の子ごとの告白の曲を読む。結果にはすべての女の子が入る(書いていない子は既定の曲)。
    /// 知らない女の子・曲は無視する。
    /// </summary>
    public static IReadOnlyDictionary<string, BgmTrack> Parse(string? value)
    {
        var result = HeroineCatalog.All.ToDictionary(h => h.Id, h => Default(h.Id));
        foreach (var part in (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (kv.Length == 2 && HeroineCatalog.Find(kv[0]) is { } h && BgmSettings.Find(kv[1]) is { } track) result[h.Id] = track;
        }
        return result;
    }

    /// <summary>女の子ごとの告白の曲を URL の lbgm= の値にする(紹介の順。既定の曲と同じ子・入っていない子は入れない)。</summary>
    public static string ToQuery(IReadOnlyDictionary<string, BgmTrack>? bgms) =>
        bgms is null ? "" : string.Join(",", HeroineCatalog.All
            .Where(h => bgms.TryGetValue(h.Id, out var t) && t.Id != Default(h.Id).Id)
            .Select(h => $"{h.Id}:{bgms[h.Id].Id}"));

    /// <summary>その女の子の告白の曲(なしなら null)。</summary>
    public static BgmTrack? TrackOf(IReadOnlyDictionary<string, BgmTrack> bgms, string heroineId) =>
        (bgms.TryGetValue(heroineId, out var t) ? t : Default(heroineId)) is var track && !BgmSettings.IsNone(track) ? track : null;
}
