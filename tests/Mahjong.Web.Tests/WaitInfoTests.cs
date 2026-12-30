using Mahjong.Core;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>リーチのときに出す待ち牌と、残りの枚数の計算。</summary>
public class WaitInfoTests
{
    private static PlayerView View(string closed, Tile? drawn, IReadOnlyList<PublicPlayerInfo> others, string dora, RuleSet? rules = null)
    {
        var used = new HashSet<int>();
        var hand = TileParser.Parse(closed, used);
        if (drawn is Tile d) { used.Add(d.Id); hand.Add(d); }
        var me = new PublicPlayerInfo(0, 25000, TileKind.East, [], [], false, hand.Count);
        return new PlayerView(0, hand, [], drawn, false, [me, .. others], TileParser.Parse(dora, used),
            TileKind.East, TileKind.East, 1, 0, 0, 0, 50, rules ?? RuleSet.Default);
    }

    private static PublicPlayerInfo Other(int seat, IReadOnlyList<Meld>? melds = null, IReadOnlyList<RiverTile>? river = null, int kita = 0) =>
        new(seat, 25000, TileKind.South, melds ?? [], river ?? [], false, 13, kita);

    [Fact]
    public void 切ったあとの待ちと_場に見えている牌を引いた残りの枚数()
    {
        // 23m 678m 678p 456s 77s + 9p。9p を切ると 1m・4m 待ち。
        // 1m は席1 の河に 1 枚とドラ表示牌に 1 枚、4m は席2 のポンで 3 枚見えている
        var used = new HashSet<int>();
        var oneM = new Tile((int)TileKind.M1 * 4 + 3);
        var pon4m = new Meld(MeldType.Pon, [new Tile(12), new Tile(13), new Tile(14)], 1);
        var called = new RiverTile(new Tile(15), false, false, IsCalled: true);   // 鳴かれた牌は副露で数えるので河では数えない
        var view = View("23m678m678p456s77s9p", null,
            [Other(1, river: [new RiverTile(oneM, false, false)]), Other(2, melds: [pon4m]), Other(3, river: [called])], "1m");

        var nine = view.Closed.First(t => t.Kind == (int)TileKind.P9);
        var waits = WaitInfo.AfterDiscard(view, nine);

        Assert.Equal([(int)TileKind.M1, (int)TileKind.M4], waits.Select(w => w.Kind));
        Assert.Equal(2, waits[0].Remaining);   // 4 − 河 1 − ドラ表示牌 1
        Assert.Equal(1, waits[1].Remaining);   // 4 − ポン 3(自分の手には無い)
    }

    [Fact]
    public void 聴牌にならない牌を切ったときは待ちなし()
    {
        var view = View("23m678m678p456s77s9p", null, [Other(1), Other(2), Other(3)], "1z");
        var two = view.Closed.First(t => t.Kind == (int)TileKind.M2);
        Assert.Empty(WaitInfo.AfterDiscard(view, two));
    }

    [Fact]
    public void リーチ中の待ちはツモった牌を除いて見る()
    {
        // 13 枚で 1m・4m 待ち。9p をツモったところ
        var view = View("23m678m678p456s77s", new Tile((int)TileKind.P9 * 4), [Other(1), Other(2), Other(3)], "1z");
        Assert.Equal([(int)TileKind.M1, (int)TileKind.M4], WaitInfo.Current(view).Select(w => w.Kind));
        Assert.All(WaitInfo.Current(view), w => Assert.Equal(4, w.Remaining));
    }

    [Fact]
    public void 自分で持っている牌と抜いた北も残りから引く()
    {
        // 北の単騎待ち(白の暗刻・123p 456p 789s)。自分の手に北 1 枚、席1 が北を 2 枚抜いている → 残り 1 枚
        var view = View("555z123p456p789s4z", null, [Other(1, kita: 2), Other(2)], "1z", RuleSet.Sanma);
        var waits = WaitInfo.Current(view);
        Assert.Equal([(int)TileKind.North], waits.Select(w => w.Kind));
        Assert.Equal(1, waits[0].Remaining);
    }
}
