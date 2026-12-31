using Mahjong.AI;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者画面で選ぶ CPU の強さ(URL の ?cpu=…)のテスト。</summary>
public class CpuSettingsTests
{
    [Fact]
    public void cpuの3桁からCPUごとの強さを決める()
    {
        Assert.Equal([AiLevel.Defensive, AiLevel.Efficiency, AiLevel.Random], CpuSettings.Parse("321"));
        Assert.Equal([AiLevel.Strongest, AiLevel.Balanced, AiLevel.Defensive], CpuSettings.Parse("543"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12")]
    [InlineData("1234")]
    [InlineData("140")]
    [InlineData("516")]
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
        Assert.Equal(5, CpuSettings.Levels.Length);   // Lv1〜Lv5
        Assert.All(CpuSettings.Levels, level => Assert.NotNull(factory.Create(level)));
    }
}

/// <summary>オート(AI が代わりに打つ)の強さ(URL の ?autolv=…)のテスト。</summary>
public class AutoLevelTests
{
    [Theory]
    [InlineData(null, AiLevel.Defensive)]
    [InlineData("", AiLevel.Defensive)]
    [InlineData("9", AiLevel.Defensive)]
    [InlineData("x", AiLevel.Defensive)]
    [InlineData("5", AiLevel.Strongest)]
    [InlineData("1", AiLevel.Random)]
    [InlineData("4", AiLevel.Balanced)]
    public void URLのautolvからオートの強さを決める(string? value, AiLevel expected) =>
        Assert.Equal(expected, GameModes.ParseAutoLevel(value));

    [Fact]
    public void 既定のLv3ならURLに付けずそれ以外は付ける()
    {
        const string baseUri = "https://example.github.io/repo/";
        Assert.Equal(baseUri, GameModes.PlayUrl(baseUri, GameMode.Normal, autoLevel: AiLevel.Defensive));
        Assert.Equal(baseUri + "?mode=battle&autolv=5", GameModes.PlayUrl(baseUri, GameMode.Battle, autoLevel: AiLevel.Strongest));
    }
}

/// <summary>卓の牌の印(ドラ・選んでいる牌と同じ種類)のテスト。</summary>
public class TileMarksTests
{
    [Fact]
    public void ドラ表示牌の次の牌と赤ドラがドラになり_選んだ牌と同じ種類に印が付く()
    {
        var marks = new TileMarks(new HashSet<int> { Mahjong.Core.TileParser.ParseOne("2m").Kind }, Mahjong.Core.TileParser.ParseOne("東").Kind);
        Assert.True(marks.IsDora(Mahjong.Core.TileParser.ParseOne("2m")));
        Assert.True(marks.IsDora(Mahjong.Core.TileParser.ParseOne("0p")));   // 赤ドラ
        Assert.False(marks.IsDora(Mahjong.Core.TileParser.ParseOne("3m")));
        Assert.Equal(" same", marks.SameClass(Mahjong.Core.TileParser.ParseOne("東")));
        Assert.Equal("", marks.SameClass(Mahjong.Core.TileParser.ParseOne("南")));
    }
}
