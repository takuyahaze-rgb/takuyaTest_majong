using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>ヒロインモードの画像・告白の音声・雀卓の画像が wwwroot に揃っているか(パスの書き間違い・入れ忘れを防ぐ)。</summary>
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
        foreach (var h in HeroineCatalog.All) { data.Add(h.Image); data.Add(h.Icon); }
        foreach (var p in HeroinePictures.Backgrounds) data.Add(p);
        foreach (var p in HeroinePictures.Rewards) data.Add(p);
        foreach (var h in HeroineCatalog.All)
        {
            foreach (var p in h.Specials) data.Add(p);
            foreach (var p in h.ConfessionPictures.Except(h.Specials)) data.Add(p);
            for (int i = 0; i < h.ConfessionLines.Count; i++) data.Add(h.ConfessionVoice(i));
            data.Add(h.IntroVoice);
            data.Add(h.SelectVoice);
        }
        foreach (var t in TableSettings.All) data.Add(t.Image);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllPictures))]
    public void 画像ファイルがある(string path) =>
        Assert.True(File.Exists(Path.Combine(WwwRoot(), path)), $"見つかりません: wwwroot/{path}");

    [Fact]
    public void 女の子のIDは重ならない() =>
        Assert.Equal(HeroineCatalog.All.Count, HeroineCatalog.All.Select(h => h.Id).Distinct().Count());

    [Fact]
    public void 全員に告白セリフと特別な画像がある() =>
        Assert.All(HeroineCatalog.All, h =>
        {
            Assert.NotEmpty(h.ConfessionLines);
            Assert.NotEmpty(h.ConfessionIntro);
            Assert.True(h.SpecialCount >= 1);
            Assert.Equal(h.Specials[0], h.ConfessionImage);
        });

    [Fact]
    public void 告白の挿絵は場面の数だけ決めてある() =>
        Assert.All(HeroineCatalog.All, h =>
        {
            if (h.ConfessionSceneNumbers is { } nums) Assert.Equal(h.ConfessionSceneCount, nums.Count);
            if (h.ConfessionIntroParts is { } parts)
                Assert.Equal(h.ConfessionIntro, string.Concat(parts));   // 分けても全文は変えない
        });

    [Fact]
    public void 玲奈の告白は場面ごとに挿絵が変わる()
    {
        var rena = HeroineCatalog.All.Single(h => h.Id == "rena");
        Assert.Equal(
            ["rena_14", "rena_8", "rena_15", "rena_16", "rena_17", "rena_18"],
            Enumerable.Range(0, rena.ConfessionSceneCount).Select(i => Path.GetFileNameWithoutExtension(rena.ConfessionPicture(i))));
        Assert.Equal(18, rena.SpecialCount);   // アルバムには 8〜18 も入る
    }

    [Fact]
    public void 全員に紹介画面のプロフィールとセリフがある() =>
        Assert.All(HeroineCatalog.All, h =>
        {
            foreach (var s in new[] { h.NameKana, h.TypeLabel, h.Age, h.Height, h.Birthday, h.Hobbies, h.ColorName, h.PlayStyle, h.ShyHabit, h.SelfIntro, h.SelectLine })
                Assert.False(string.IsNullOrWhiteSpace(s));
            Assert.NotEmpty(h.Traits);
        });
}

/// <summary>ご褒美の絵の選び方。</summary>
public class HeroineRewardPickTests
{
    [Fact]
    public void 前と同じ絵は続けて出さない()
    {
        var random = new Random(1);
        string? previous = null;
        for (int i = 0; i < 200; i++)
        {
            var next = HeroinePictures.Pick(HeroinePictures.Rewards, previous, random);
            Assert.NotEqual(previous, next);
            Assert.Contains(next, HeroinePictures.Rewards);
            previous = next;
        }
    }

    [Fact]
    public void 絵が1枚だけなら同じ絵でも出す() =>
        Assert.Equal("a.jpg", HeroinePictures.Pick(["a.jpg"], "a.jpg"));

    [Fact]
    public void 思い出の6コマがすべてご褒美に入っている() =>
        Assert.Equal(6, HeroinePictures.Rewards.Count(p => p.Contains("/memories_")));
}
