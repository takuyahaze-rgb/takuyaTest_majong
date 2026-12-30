using Mahjong.Server;

namespace Mahjong.Server.Tests;

public class OwnerKeyTests
{
    [Fact]
    public void 置いていなければ誰も合わない()
    {
        Assert.False(new OwnerKey(null).IsConfigured);
        Assert.False(new OwnerKey("  ").Matches("  "));
        Assert.False(new OwnerKey("").Matches(""));
    }

    [Fact]
    public void 全角と半角の違いは同じとみなす()
    {
        var k = new OwnerKey("Abc123");
        Assert.True(k.IsConfigured);
        Assert.True(k.Matches("Abc123"));
        Assert.True(k.Matches("Ａｂｃ１２３"));
        Assert.True(k.Matches(" Abc123　"));
        Assert.False(k.Matches("abc123"));   // 大文字と小文字は別のまま
        Assert.False(k.Matches("Abc12"));
    }

    [Fact]
    public void 環境変数の値を囲む引用符は外す()
    {
        Assert.True(new OwnerKey("\"Abc123\"").Matches("Abc123"));
        Assert.True(new OwnerKey("'Abc123'").Matches("Abc123"));
        Assert.False(new OwnerKey("Abc123").Matches("\"Abc123\""));
    }
}
