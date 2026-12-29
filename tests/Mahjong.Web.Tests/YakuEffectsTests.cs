using Mahjong.Core;
using Mahjong.Core.Yakus;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>役の演出(画像・掛け声)が、点数計算に出てくるすべての名前に用意されているか。</summary>
public class YakuEffectsTests
{
    /// <summary>点数計算の結果に出てくる名前(すべての役・ドラ・満貫などの区切り・流し満貫)。</summary>
    public static TheoryData<string> AllNames()
    {
        var names = new HashSet<string>(StandardYaku.Create().Select(y => y.Name)) { "ドラ", "赤ドラ", "裏ドラ", "抜きドラ", "流し満貫" };
        // 区切りの名前は点数表から集める(1〜13 翻と、役満の倍数 1〜3)
        for (int han = 1; han <= 13; han++)
            if (ScoreTable.BasePoints(han, 30).LimitName is string limit) names.Add(limit);
        for (int count = 1; count <= 3; count++)
            names.Add(ScoreTable.BasePoints(13, 30, count).LimitName!);
        var data = new TheoryData<string>();
        foreach (var n in names) data.Add(n);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllNames))]
    public void 名前ごとに演出がある(string name) =>
        Assert.True(YakuEffects.Find(name) is not null, $"演出がありません: {name}");

    [Fact]
    public void 演出の画像と掛け声のファイルがある()
    {
        string wwwroot = WwwRoot();
        Assert.All(YakuEffects.All, e =>
        {
            Assert.True(File.Exists(Path.Combine(wwwroot, e.Image)), $"見つかりません: wwwroot/{e.Image}");
            Assert.True(File.Exists(Path.Combine(wwwroot, e.Voice)), $"見つかりません: wwwroot/{e.Voice}");
        });
    }

    [Fact]
    public void 名前とファイル名は重ならない()
    {
        Assert.Equal(YakuEffects.All.Count, YakuEffects.All.Select(e => e.Name).Distinct().Count());
        Assert.Equal(YakuEffects.All.Count, YakuEffects.All.Select(e => e.Id).Distinct().Count());
    }

    [Fact]
    public void 役牌は牌の名前だけを大きく書く()
    {
        Assert.Equal("中", YakuEffects.Find("役牌 中")!.Label);
        Assert.Equal("断么九", YakuEffects.Find("断么九")!.Label);
    }

    private static string WwwRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Mahjong.Web", "wwwroot");
    }
}
