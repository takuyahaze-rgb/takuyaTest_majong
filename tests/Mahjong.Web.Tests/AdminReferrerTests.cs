using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>クレジットの「管理者画面へ」で、飛ぶ前の URL を覚えておく形。</summary>
public class AdminReferrerTests
{
    [Fact]
    public void 発行したURLならIDが分かり_ほかのURLはnull()
    {
        Assert.Equal("abc123", AdminReferrer.LinkIdOf("https://example/game/?t=abc123"));
        Assert.Equal("abc123", AdminReferrer.LinkIdOf("https://example/?mode=battle&t=abc123&room=1234#x"));
        Assert.Null(AdminReferrer.LinkIdOf("https://example/?mode=battle&room=1234"));
        Assert.Null(AdminReferrer.LinkIdOf("https://example/"));
        Assert.Null(AdminReferrer.LinkIdOf("https://example/?t="));
        Assert.Null(AdminReferrer.LinkIdOf(null));
    }

    [Fact]
    public void 保存した形から読み戻せる_壊れていたらnull()
    {
        var from = new AdminReferrer(new DateTime(2026, 12, 31, 3, 4, 5, DateTimeKind.Utc), "https://example/?t=abc&room=1");
        Assert.Equal(from, AdminReferrer.Parse(from.Format()));
        Assert.Equal("abc", AdminReferrer.Parse(from.Format())!.LinkId);
        Assert.Null(AdminReferrer.Parse(null));
        Assert.Null(AdminReferrer.Parse("こわれた"));
        Assert.Null(AdminReferrer.Parse("2026-12-31T00:00:00Z\n"));
    }
}
