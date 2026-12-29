namespace Mahjong.Web.Game;

/// <summary>遊び方の種類。URL の ?mode=… で選ぶ(管理者画面でそれぞれの URL を発行する)。</summary>
public enum GameMode
{
    /// <summary>通常モード(普通の麻雀)。</summary>
    Normal,

    /// <summary>ヒロインモード(専用の牌で、女の子を選んで好感度を上げる)。</summary>
    Heroine,

    /// <summary>対戦モード(ほかの人と最大 4 人で対局する。足りない席は CPU。通常の牌だけ)。</summary>
    Battle,
}

public static class GameModes
{
    /// <summary>管理者画面に並べる順。</summary>
    public static readonly GameMode[] All = [GameMode.Normal, GameMode.Heroine, GameMode.Battle];

    /// <summary>URL の mode= に書く値。</summary>
    public static string ToQuery(GameMode mode) => mode switch
    {
        GameMode.Heroine => "heroine",
        GameMode.Battle => "battle",
        _ => "normal",
    };

    /// <summary>URL の mode= の値からモードを決める。無い・知らない値なら通常モード。</summary>
    public static GameMode Parse(string? value) => value?.ToLowerInvariant() switch
    {
        "heroine" => GameMode.Heroine,
        "battle" => GameMode.Battle,
        _ => GameMode.Normal,
    };

    public static string DisplayName(GameMode mode) => mode switch
    {
        GameMode.Heroine => "ヒロインモード",
        GameMode.Battle => "対戦モード",
        _ => "通常モード",
    };

    public static string Description(GameMode mode) => mode switch
    {
        GameMode.Heroine => "専用の牌で遊ぶ。対局前に攻略する女の子を選び、和了するたびに好感度(ハート最大5個)が1つ増える。ハートが5個貯まると告白され、特別な画像が手に入る。",
        GameMode.Battle => "ほかの人と最大4人で対局する(通常の牌)。部屋を作って番号か招待 URL を送り、そろったら開始。足りない席は CPU が入る。制限時間と CPU の強さは部屋を作った人が待機画面で選ぶ。対戦サーバーにつなぐのはこのモードだけ。",
        _ => "標準のリーチ麻雀。",
    };

    /// <summary>牌画像のフォルダ(wwwroot/images/ からの相対パス)。</summary>
    public static string TileFolder(GameMode mode) => mode switch
    {
        GameMode.Heroine => "heroine/tiles",
        _ => "tiles",
    };

    /// <summary>
    /// そのモードで遊ぶ URL。<paramref name="baseUri"/> はアプリの基準 URL(NavigationManager.BaseUri、末尾は /)。
    /// 通常モードは mode を付けない(今までの URL のままで遊べるようにする)。
    /// CPU の強さは既定値(全員 Lv2)のとき、雀卓は既定値(緑の羅紗)のときは付けない。
    /// </summary>
    /// <remarks>オートの強さ(<paramref name="autoLevel"/>)は既定値(Lv5)のときは付けない。</remarks>
    public static string PlayUrl(string baseUri, GameMode mode, IReadOnlyList<Mahjong.AI.AiLevel>? cpuLevels = null, TableStyle? table = null,
        Mahjong.AI.AiLevel? autoLevel = null)
    {
        var query = new List<string>();
        if (mode != GameMode.Normal) query.Add($"mode={ToQuery(mode)}");
        if (mode != GameMode.Battle && cpuLevels is not null && !CpuSettings.IsDefault(cpuLevels)) query.Add($"cpu={CpuSettings.ToQuery(cpuLevels)}");
        if (table is not null && !TableSettings.IsDefault(table)) query.Add($"table={table.Id}");
        if (autoLevel is { } lv && lv != DefaultAutoLevel) query.Add($"autolv={(int)lv}");
        return query.Count == 0 ? baseUri : $"{baseUri}?{string.Join("&", query)}";
    }

    /// <summary>オート(AI が代わりに打つ)の強さの既定値。</summary>
    public const Mahjong.AI.AiLevel DefaultAutoLevel = Mahjong.AI.AiLevel.Strongest;

    /// <summary>URL の autolv= の値からオートの強さを決める。1〜5 でなければ既定値(Lv5)。</summary>
    public static Mahjong.AI.AiLevel ParseAutoLevel(string? value) =>
        int.TryParse(value, out int lv) && CpuSettings.Levels.Contains((Mahjong.AI.AiLevel)lv) ? (Mahjong.AI.AiLevel)lv : DefaultAutoLevel;
}
