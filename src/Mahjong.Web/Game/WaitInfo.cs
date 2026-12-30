using Mahjong.Core;

namespace Mahjong.Web.Game;

/// <summary>待ち牌 1 種類と、まだ見えていない枚数(山や他家の手牌にあるかもしれない枚数)。</summary>
public sealed record WaitTile(int Kind, int Remaining)
{
    /// <summary>表示用の牌(赤ではない 1 枚目)。</summary>
    public Tile Tile => new(Kind * 4);
}

/// <summary>
/// リーチのときに出す待ち牌の計算。残りの枚数は、4 枚から自分の手牌・全員の河と副露・抜いた北・ドラ表示牌に
/// 見えている枚数を引いたもの(他家の手牌と山の中の牌は分からないので「残り」に数える)。
/// </summary>
public static class WaitInfo
{
    /// <summary>その牌を切ったら何を待つか(切ったあと聴牌でなければ空)。</summary>
    public static IReadOnlyList<WaitTile> AfterDiscard(PlayerView view, Tile discard)
    {
        var counts = view.ClosedCounts();
        if (counts[discard.Kind] == 0) return [];
        counts[discard.Kind]--;
        // 切った牌は河に出るので、見えている枚数は変わらない
        return Build(view, Waits.Calculate(counts, view.Melds.Count));
    }

    /// <summary>今の手牌の待ち(自分の番でツモった牌があるときは、その牌を除いた 13 枚で見る)。</summary>
    public static IReadOnlyList<WaitTile> Current(PlayerView view)
    {
        var counts = view.ClosedCounts();
        if (view.DrawnTile is Tile drawn && view.Closed.Count % 3 == 2 && counts[drawn.Kind] > 0) counts[drawn.Kind]--;
        if (view.Closed.Count % 3 == 2 && view.DrawnTile is null) return [];   // 鳴いた直後など、切る前の 14 枚
        return Build(view, Waits.Calculate(counts, view.Melds.Count));
    }

    /// <summary>牌の種類ごとに、見えている枚数を数える。</summary>
    public static int[] VisibleCounts(PlayerView view)
    {
        var seen = new int[TileKinds.Count];
        foreach (var t in view.Closed) seen[t.Kind]++;
        foreach (var p in view.Players)
        {
            foreach (var m in p.Melds) foreach (var t in m.Tiles) seen[t.Kind]++;
            foreach (var d in p.River) if (!d.IsCalled) seen[d.Tile.Kind]++;   // 鳴かれた牌は鳴いた人の副露で数える
            seen[(int)TileKind.North] += p.KitaCount;
        }
        foreach (var t in view.DoraIndicators) seen[t.Kind]++;
        return seen;
    }

    private static IReadOnlyList<WaitTile> Build(PlayerView view, IReadOnlyList<int> waits)
    {
        if (waits.Count == 0) return [];
        var seen = VisibleCounts(view);
        return waits.Select(k => new WaitTile(k, Math.Max(0, TotalOf(view, k) - seen[k]))).ToList();
    }

    /// <summary>その牌が全部で何枚あるか(3 人打ちは萬子の 2〜8 が無い)。</summary>
    private static int TotalOf(PlayerView view, int kind) =>
        view.Rules.IsSanma && kind >= (int)TileKind.M2 && kind <= (int)TileKind.M8 ? 0 : 4;
}
