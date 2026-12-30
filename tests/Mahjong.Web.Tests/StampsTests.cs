using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

public class StampsTests
{
    [Fact]
    public void スタンプは8個で_IDは対戦サーバーに送れる形で重ならず_画像がある()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        Assert.Equal(8, Stamps.All.Count);
        Assert.Equal(Stamps.All.Count, Stamps.All.Select(s => s.Id).Distinct().Count());
        foreach (var s in Stamps.All)
        {
            Assert.True(SeatStamp.IsValidId(s.Id), s.Id);
            Assert.True(File.Exists(Path.Combine(root, s.Image)), $"{s.Image} が無い");
            Assert.Same(s, Stamps.Find(s.Id));
        }
        Assert.Null(Stamps.Find("nothing"));
    }

    [Fact]
    public void 時間は対戦サーバーと同じ()
    {
        var timing = new BattleTiming();
        Assert.Equal(Stamps.ShowMs, timing.StampShowMs);
        Assert.Equal(Stamps.CooldownMs, timing.StampCooldownMs);
    }
}
