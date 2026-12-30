using Mahjong.Web.Components;

namespace Mahjong.Web.Tests;

/// <summary>終局の順位表のメダルと点数の棒。</summary>
public class FinalResultViewTests
{
    [Fact]
    public void メダルは1位から3位まで_4位は数字()
    {
        Assert.Equal(["🥇", "🥈", "🥉", "4"], new[] { 1, 2, 3, 4 }.Select(FinalResultView.Medal));
    }

    [Fact]
    public void 点数の棒はいちばん多い人を100にして_マイナスや0点でも少しは見せる()
    {
        Assert.Equal(100, FinalResultView.BarPercent(48000, 48000));
        Assert.Equal(50, FinalResultView.BarPercent(24000, 48000));
        Assert.Equal(4, FinalResultView.BarPercent(-3000, 48000));
        Assert.Equal(0, FinalResultView.BarPercent(0, 0));
    }
}
