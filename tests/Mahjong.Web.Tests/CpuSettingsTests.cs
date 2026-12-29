using Mahjong.AI;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者画面で選ぶ CPU の強さ(URL の ?cpu=…)のテスト。</summary>
public class CpuSettingsTests
{
    [Fact]
    public void cpuの3桁からCPUごとの強さを決める() =>
        Assert.Equal([AiLevel.Defensive, AiLevel.Efficiency, AiLevel.Random], CpuSettings.Parse("321"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("1234")]
    [InlineData("140")]
    [InlineData("abc")]
    public void 不正な値なら全員Lv2(string? value) =>
        Assert.Equal(CpuSettings.Default, CpuSettings.Parse(value));

    [Fact]
    public void 発行したURLを読み戻すと同じ強さになる()
    {
        const string baseUri = "https://example.github.io/repo/";
        AiLevel[] levels = [AiLevel.Random, AiLevel.Defensive, AiLevel.Efficiency];

        Assert.Equal(baseUri + "?mode=heroine&cpu=132", GameModes.PlayUrl(baseUri, GameMode.Heroine, levels));
        Assert.Equal(baseUri + "?cpu=132", GameModes.PlayUrl(baseUri, GameMode.Normal, levels));
        Assert.Equal(levels, CpuSettings.Parse(CpuSettings.ToQuery(levels)));
    }

    [Fact]
    public void 既定の強さならURLに付けない()
    {
        const string baseUri = "https://example.github.io/repo/";
        Assert.Equal(baseUri, GameModes.PlayUrl(baseUri, GameMode.Normal, CpuSettings.Default));
        Assert.Equal(baseUri + "?mode=heroine", GameModes.PlayUrl(baseUri, GameMode.Heroine, CpuSettings.Default));
    }

    [Fact]
    public void 選べる強さはすべてAIを作れる()
    {
        var factory = new AgentFactory();
        Assert.Equal(3, CpuSettings.Levels.Length);
        Assert.All(CpuSettings.Levels, level => Assert.NotNull(factory.Create(level)));
    }
}
