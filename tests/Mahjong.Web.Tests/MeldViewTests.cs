using Mahjong.Web.Components;

namespace Mahjong.Web.Tests;

public class MeldViewTests
{
    [Theory]
    // 4 人打ち: 上家(左の人)から鳴いたら左端、対面からなら 2 枚目、下家(右の人)からなら右端
    [InlineData(3, 0, 4, 2, 0)]
    [InlineData(2, 0, 4, 2, 1)]
    [InlineData(1, 0, 4, 2, 2)]
    [InlineData(2, 0, 4, 3, 1)]   // 対面からの大明槓は 2 枚目
    [InlineData(1, 0, 4, 3, 3)]   // 下家からの大明槓は右端
    // 相手の副露も、その人から見た向きで決める(席 1 の人が席 0 から鳴いたら、その人の上家なので左端)
    [InlineData(0, 1, 4, 2, 0)]
    [InlineData(2, 1, 4, 2, 2)]
    // 3 人打ち: 下家(席 1)からなら右端、上家(席 2)からなら左端
    [InlineData(1, 0, 3, 2, 2)]
    [InlineData(2, 0, 3, 2, 0)]
    public void 鳴いた牌を倒す位置は出した人の向き(int fromSeat, int seat, int players, int rest, int expected)
    {
        Assert.Equal(expected, MeldView.CalledPosition(fromSeat, seat, players, rest));
    }
}
