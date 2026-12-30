namespace Mahjong.Web.Game;

/// <summary>管理者が自分の席の近くに出せるアイコン 1 つ(画像は images/heroine/icons/{Id}.png。128×128 の丸い PNG)。</summary>
/// <param name="Id">ID(対戦サーバーに送る。英小文字・数字・_ だけ)。</param>
/// <param name="Name">名前(ボタンの説明に出す)。</param>
/// <param name="Color">アイコンの縁の色(#rrggbb)。</param>
public sealed record OwnerIcon(string Id, string Name, string Color)
{
    public string Icon => $"images/heroine/icons/{Id}.png";
}

/// <summary>
/// 管理者が選べるアイコン(ヒロインモードの女の子 → ずんだもんの順)。
/// 女の子のアイコンは tools/ImagePrep(-- --icons)でアイコン画像から、ずんだもんは stamp/Zundamon/ の立ち絵から作る(素材フォルダ mahjong_heroine_icons/ にも置く)。
/// </summary>
public static class OwnerIcons
{
    public static readonly IReadOnlyList<OwnerIcon> All =
    [
        .. HeroineCatalog.All.Select(h => new OwnerIcon(h.Id, h.Name, h.Color)),
        new("zundamon", "ずんだもん", "#5cbf3a"),
    ];

    /// <summary>ID からアイコンを探す(知らない ID なら null)。</summary>
    public static OwnerIcon? Find(string? id) => All.FirstOrDefault(i => i.Id == id);
}
