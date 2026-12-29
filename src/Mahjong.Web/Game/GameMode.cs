namespace Mahjong.Web.Game;

/// <summary>遊び方の種類。URL の ?mode=… で選ぶ(管理者画面でそれぞれの URL を発行する)。</summary>
public enum GameMode
{
    /// <summary>通常モード(普通の麻雀)。</summary>
    Normal,

    /// <summary>ヒロインモード(専用の牌で、女の子を選んで好感度を上げる)。</summary>
    Heroine,
}

public static class GameModes
{
    /// <summary>管理者画面に並べる順。</summary>
    public static readonly GameMode[] All = [GameMode.Normal, GameMode.Heroine];

    /// <summary>URL の mode= に書く値。</summary>
    public static string ToQuery(GameMode mode) => mode switch
    {
        GameMode.Heroine => "heroine",
        _ => "normal",
    };

    /// <summary>URL の mode= の値からモードを決める。無い・知らない値なら通常モード。</summary>
    public static GameMode Parse(string? value) =>
        string.Equals(value, "heroine", StringComparison.OrdinalIgnoreCase) ? GameMode.Heroine : GameMode.Normal;

    public static string DisplayName(GameMode mode) => mode switch
    {
        GameMode.Heroine => "ヒロインモード",
        _ => "通常モード",
    };

    public static string Description(GameMode mode) => mode switch
    {
        GameMode.Heroine => "専用の牌で遊ぶ。対局前に攻略する女の子を選び、和了するたびに好感度(ハート最大5個)が1つ増える。ハートが5個貯まると告白され、特別な画像が手に入る。",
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
    public static string PlayUrl(string baseUri, GameMode mode, IReadOnlyList<Mahjong.AI.AiLevel>? cpuLevels = null, TableStyle? table = null)
    {
        var query = new List<string>();
        if (mode != GameMode.Normal) query.Add($"mode={ToQuery(mode)}");
        if (cpuLevels is not null && !CpuSettings.IsDefault(cpuLevels)) query.Add($"cpu={CpuSettings.ToQuery(cpuLevels)}");
        if (table is not null && !TableSettings.IsDefault(table)) query.Add($"table={table.Id}");
        return query.Count == 0 ? baseUri : $"{baseUri}?{string.Join("&", query)}";
    }
}
