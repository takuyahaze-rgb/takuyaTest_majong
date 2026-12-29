using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

public class SeatLayoutTests
{
    [Fact]
    public void 四人打ちは右_奥_左に並べる()
    {
        Assert.Equal([0, 1, 2, 3], Enumerable.Range(0, 4).Select(s => SeatLayout.Position(s, 4)));
        Assert.Equal(["", "下家", "対面", "上家"], Enumerable.Range(0, 4).Select(s => SeatLayout.Name(s, 4)));
    }

    [Fact]
    public void 三人打ちは奥を空けて右と左に並べる()
    {
        Assert.Equal([0, 1, 3], Enumerable.Range(0, 3).Select(s => SeatLayout.Position(s, 3)));
        Assert.Equal(["", "下家", "上家"], Enumerable.Range(0, 3).Select(s => SeatLayout.Name(s, 3)));
    }
}
