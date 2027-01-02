namespace Mahjong.Web.Game;

/// <summary>自分の席の近くに出せるアイコン 1 つ(画像は images/heroine/icons/{Id}.png。128×128 の丸い PNG)。</summary>
/// <param name="Id">ID(対戦サーバーに送る。英小文字・数字・_ だけ)。</param>
/// <param name="Name">名前(ボタンの説明に出す)。</param>
/// <param name="Color">アイコンの縁の色(#rrggbb)。</param>
public sealed record OwnerIcon(string Id, string Name, string Color)
{
    public string Icon => $"images/heroine/icons/{Id}.png";
}

/// <summary>
/// 遊ぶ人が詳細設定で選べるアイコン(ヒロインモードの女の子とゲストのずんだもん。HeroineCatalog の順)。選べるものは管理者画面で URL ごとに決める(icons=)。
/// 女の子のアイコンは tools/ImagePrep(-- --icons)でアイコン画像から、ずんだもんは stamp/Zundamon/ の立ち絵から作る(素材フォルダ mahjong_heroine_icons/ にも置く)。
/// </summary>
public static class OwnerIcons
{
    public static readonly IReadOnlyList<OwnerIcon> All =
    [
        .. HeroineCatalog.All.Select(h => new OwnerIcon(h.Id, h.Name, h.Color)),   // ゲストのずんだもんも入る
    ];

    /// <summary>ID からアイコンを探す(知らない ID なら null)。</summary>
    public static OwnerIcon? Find(string? id) => All.FirstOrDefault(i => i.Id == id);

    /// <summary>URL のキー(選べるアイコン。icons=zundamon,rena)。付いていなければアイコンは選べない。</summary>
    public const string Key = "icons";

    /// <summary>管理者画面で最初に選んでおくアイコン(なし。ずんだもんのアイコンもおでかけモードで手に入れる)。</summary>
    public static IReadOnlyList<string> DefaultAllowed { get; } = [];

    /// <summary>アイコンの ID の並びから、知っているアイコンの ID だけを残す(並びは <see cref="All"/> の順)。</summary>
    public static IReadOnlyList<string> KnownIds(IEnumerable<string>? ids)
    {
        var set = ids?.ToHashSet() ?? [];
        return All.Where(i => set.Contains(i.Id)).Select(i => i.Id).ToArray();
    }

    /// <summary>URL の icons= の値から、選べるアイコンの ID を読む(知らない ID は捨てる)。</summary>
    public static IReadOnlyList<string> ParseAllowed(string? value) =>
        KnownIds((value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>選べるアイコンを URL の値にする(並びは <see cref="All"/> の順。1 つも無ければ空)。</summary>
    public static string ToQuery(IEnumerable<string>? allowed) => string.Join(",", KnownIds(allowed));
}
