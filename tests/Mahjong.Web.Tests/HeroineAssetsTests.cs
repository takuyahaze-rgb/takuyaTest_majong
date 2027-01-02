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
        foreach (var p in HeroinePictures.ZundamonRewards) data.Add(p);
        data.Add(HeroinePictures.ZundamonBackgroundPortrait);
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
            foreach (var s in new[] { h.NameKana, h.TypeLabel, h.Hobbies, h.ColorName, h.PlayStyle, h.ShyHabit, h.SelfIntro, h.SelectLine })
                Assert.False(string.IsNullOrWhiteSpace(s));
            // ゲスト(ずんだもん)は年齢・身長・誕生日の代わりに正体を出す
            foreach (var s in h.IsGuest ? new[] { h.Identity } : new[] { h.Age, h.Height, h.Birthday })
                Assert.False(string.IsNullOrWhiteSpace(s), h.Name);
            Assert.NotEmpty(h.Traits);
        });

    [Fact]
    public void ずんだもんはゲストで告白の代わりに相棒認定()
    {
        var z = HeroineCatalog.Find("zundamon")!;
        Assert.True(z.IsGuest);
        Assert.Equal("相棒認定", z.BondName);
        Assert.Equal(Heroine.MaxHearts, z.Reactions.Count);
        Assert.Equal(5, z.LossLines.Count);
        // 「はんぶんこ」の前に、包みの中身のナレーションが入る
        Assert.Contains("はんぶんこ", z.ConfessionLines[5]);
        Assert.Equal("包みの中身は、ずんだ餅がふたつ。", z.ConfessionNarration(5));
        Assert.Null(z.ConfessionNarration(0));
        // 相棒認定の場面の挿絵は「相棒認定 画像とボイスの対応.txt」のとおり(地の文 2 つとセリフ 1 は絵 1、セリフ 2・3 は絵 2 …)
        Assert.Equal(7, z.ConfessionLines.Count);
        Assert.Equal(
            ["zundamon_1", "zundamon_1", "zundamon_1", "zundamon_2", "zundamon_2", "zundamon_3", "zundamon_3", "zundamon_4", "zundamon_5"],
            Enumerable.Range(0, z.ConfessionSceneCount).Select(i => Path.GetFileNameWithoutExtension(z.ConfessionPicture(i))));
        Assert.Equal(7, z.SpecialCount);   // アルバムには場面の絵 5 枚と立ち絵 2 枚
        // ほかの子はゲストではない。恋愛の相手の子は「告白」、実の妹の未羽は「妹の本音」
        Assert.All(HeroineCatalog.All.Where(h => h.Id != "zundamon"), h => { Assert.False(h.IsGuest); Assert.Equal(h.Id == "miu" ? "妹の本音" : "告白", h.BondName); });
    }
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

    [Fact]
    public void ずんだもんで勝ったときのご褒美はずんだもんの絵だけ()
    {
        Assert.All(HeroinePictures.RewardsFor("zundamon"), p => Assert.Contains("zundamon", p));
        Assert.Equal(HeroinePictures.Rewards, HeroinePictures.RewardsFor("rena"));
        // 相棒認定の場面の絵(specials/zundamon_3〜7)は、認定の前に見せない
        Assert.DoesNotContain(HeroinePictures.RewardsFor("zundamon"), p => HeroineCatalog.Find("zundamon")!.ConfessionPictures.Contains(p));
    }

    [Fact]
    public void 告白されるとスタンプのある子は対局で使えるスタンプがもらえる()
    {
        var rena = HeroineCatalog.Find("rena")!;
        var zundamon = HeroineCatalog.Find("zundamon")!;
        // スタンプの絵がある子だけ(ID は一覧にあるキャラクタースタンプ)
        Assert.Equal(["rena_1", "rena_2"], rena.RewardStamps);
        Assert.Equal(["zundamon_1", "zundamon_2"], zundamon.RewardStamps);
        Assert.Equal(["hiyori_1", "hiyori_2", "hiyori_3", "hiyori_4"], HeroineCatalog.Find("hiyori")!.RewardStamps);
        Assert.Equal(["miu_1", "miu_2", "miu_3", "miu_4"], HeroineCatalog.Find("miu")!.RewardStamps);
        Assert.All(HeroineCatalog.All.SelectMany(h => h.RewardStamps), id => Assert.Contains(Stamps.CharacterStamps, s => s.Id == id));
        Assert.Equal(new HashSet<string> { "rena_1", "rena_2", "miu_1", "miu_2", "miu_3", "miu_4" }, HeroineCatalog.RewardStamps(id => id is "rena" or "miu"));
        Assert.Equal(new HashSet<string> { "rena_1", "rena_2" }, HeroineCatalog.RewardStamps(id => id is "rena"));
        Assert.Empty(HeroineCatalog.RewardStamps(_ => false));
    }

    [Fact]
    public void 好感度が1以上の子と告白済みの子のアイコンが手に入る()
    {
        var hearts = new Dictionary<string, int> { ["rena"] = 1, ["miu"] = 0, ["hiyori"] = 5 };
        var icons = HeroineCatalog.EarnedIcons(id => hearts.GetValueOrDefault(id), id => id == "zundamon");
        Assert.Equal(OwnerIcons.KnownIds(["rena", "hiyori", "zundamon"]), icons);   // 並びはアイコンの順
        Assert.Empty(HeroineCatalog.EarnedIcons(_ => 0, _ => false));
        Assert.All(HeroineCatalog.All, h => Assert.NotNull(OwnerIcons.Find(h.Id)));   // どの子にもアイコンがある
    }

    [Fact]
    public void 管理者画面ではずんだもんをいちばん先に並べ_最初から解放しておく()
    {
        Assert.Equal("zundamon", HeroineCatalog.AdminOrder[0].Id);
        Assert.Equal(HeroineCatalog.All.Count, HeroineCatalog.AdminOrder.Count);
        Assert.Equal(["zundamon"], HeroineCatalog.DefaultUnlocked);
    }

    [Fact]
    public void どの画面も_ずんだもん_ひより_玲奈_美月_美羽の順に並べる()
    {
        string[] order = ["zundamon", "hiyori", "rena", "mitsuki", "miu"];
        Assert.Equal(order, HeroineCatalog.All.Select(h => h.Id));
        Assert.Equal(order, HeroineCatalog.AdminOrder.Select(h => h.Id));
        Assert.Equal(order, OwnerIcons.All.Select(i => i.Id).Where(order.Contains));
        // 声の枠・キャラクタースタンプも同じ順
        Assert.Equal(order, HeroineVoices.Slots.Select(v => v.HeroineId).Distinct());
        Assert.Equal(order, Stamps.Characters.Select(c => c.Id));
        Assert.Equal(order, Stamps.CharacterStamps.Select(s => s.Character).Distinct());
        // URL に遊べる子を書くときも同じ順
        Assert.Equal("hiyori,rena", GameModes.ToHeroinesQuery(["rena", "hiyori"]));
    }
}
