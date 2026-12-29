using Mahjong.Core;

namespace Mahjong.Web.Game;

/// <summary>
/// 卓の牌に付ける印: ドラ(キラキラ光らせる)と、手牌で選んでいる牌と同じ種類の牌(河・副露・ドラ表示牌で目立たせる)。
/// </summary>
/// <param name="DoraKinds">ドラの牌の種類(ドラ表示牌の次の牌)。</param>
/// <param name="FocusKind">手牌で選んでいる牌の種類(選んでいなければ null)。</param>
public sealed record TileMarks(IReadOnlySet<int> DoraKinds, int? FocusKind)
{
    public static TileMarks From(PlayerView view, int? focusKind) =>
        new(view.DoraIndicators.Select(t => TileKinds.DoraFromIndicator(t.Kind, view.Rules.IsSanma)).ToHashSet(), focusKind);

    /// <summary>ドラか(表ドラと赤ドラ)。</summary>
    public bool IsDora(Tile t) => t.IsRed || DoraKinds.Contains(t.Kind);

    /// <summary>選んでいる牌と同じ種類なら " same"(CSS クラス)。</summary>
    public string SameClass(Tile t) => FocusKind == t.Kind ? " same" : "";
}
