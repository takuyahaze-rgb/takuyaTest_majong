using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>ヒロインモードで使う画像が wwwroot に揃っているか(パスの書き間違い・入れ忘れを防ぐ)。</summary>
public class HeroineAssetsTests
{
    private static string WwwRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Mahjong.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "Mahjong.Web", "wwwroot");
    }

    public static TheoryData<string> AllPictures()
    {
        var data = new TheoryData<string>();
        foreach (var h in HeroineCatalog.All) data.Add(h.Image);
        foreach (var p in HeroinePictures.Backgrounds) data.Add(p);
        foreach (var p in HeroinePictures.Rewards) data.Add(p);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllPictures))]
    public void 画像ファイルがある(string path) =>
        Assert.True(File.Exists(Path.Combine(WwwRoot(), path)), $"見つかりません: wwwroot/{path}");

    [Fact]
    public void 女の子のIDは重ならない() =>
        Assert.Equal(HeroineCatalog.All.Count, HeroineCatalog.All.Select(h => h.Id).Distinct().Count());
}
