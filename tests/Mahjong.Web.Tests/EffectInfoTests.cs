using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>演出を、画面を作り直したときにもう一度出さないこと。</summary>
public class EffectInfoTests
{
    [Fact]
    public void 出したばかりの演出だけを出す()
    {
        var now = DateTime.UtcNow;
        var effect = new EffectInfo(1, "ron", EffectInfo.Center, true) { ShownAt = now };
        Assert.True(effect.IsFresh(now));
        Assert.True(effect.IsFresh(now.AddMilliseconds(EffectInfo.FreshMs - 100)));
        Assert.False(effect.IsFresh(now.AddMilliseconds(EffectInfo.FreshMs + 100)));   // 管理者画面から戻ったときなど
        Assert.False((effect with { ShownAt = DateTime.MinValue }).IsFresh(now));      // 対戦に入り直したときの前の演出
        Assert.True(new EffectInfo(2, "pon", 1, false).IsFresh(DateTime.UtcNow));      // 作った時刻が入る
    }
}
