using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>女の子の声(管理者が URL の設定 hvoice= で選ぶ)。</summary>
public class HeroineVoicesTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void 女の子の声をURLの設定で読み書きする()
    {
        // 指定なしなら、オリジナルの声がある子(玲奈・ひより・ずんだもん)はその声。ほかの子は標準
        var defaults = HeroineVoices.Parse(null);
        Assert.Equal(5, defaults.Count);
        Assert.Equal("四国めたん", defaults["rena"].Name);
        Assert.Equal("春日部つむぎ", defaults["hiyori"].Name);
        Assert.Equal("ずんだもん", defaults["zundamon"].Name);
        Assert.Equal("冥鳴ひまり", defaults["mitsuki"].Name);
        Assert.Equal("猫使ビィ", defaults["miu"].Name);
        Assert.Equal("", HeroineVoices.ToQuery(defaults));             // 既定と同じなら付けない
        Assert.Equal("metan", HeroineVoices.DefaultFor("rena")!.Id);
        Assert.Equal("bii", HeroineVoices.DefaultFor("miu")!.Id);

        // 知らない子・声は無視する(玲奈は既定の声のまま)
        var voices = HeroineVoices.Parse("rena:metan, miu:metan,xyz:metan,mitsuki:abc");
        Assert.Equal(["hiyori", "mitsuki", "miu", "rena", "zundamon"], voices.Keys.Order());
        Assert.Equal("metan", voices["rena"].Id);
        Assert.Equal("", HeroineVoices.ToQuery(voices));

        // 標準の声にした子は rena:standard と書く
        var standard = HeroineVoices.Parse("rena:standard");
        Assert.Equal(["hiyori", "mitsuki", "miu", "zundamon"], standard.Keys.Order());
        Assert.Equal("rena:standard", HeroineVoices.ToQuery(standard));
        Assert.Empty(HeroineVoices.Parse("rena:standard,hiyori:standard,zundamon:standard,mitsuki:standard,miu:standard"));
        Assert.Equal("zundamon:standard,hiyori:standard,rena:standard,mitsuki:standard,miu:standard", HeroineVoices.ToQuery(new Dictionary<string, HeroineVoice>()));
        Assert.Equal("", HeroineVoices.ToQuery(null));
        Assert.Single(HeroineVoices.For("rena"));
        Assert.Single(HeroineVoices.For("miu"));
    }

    [Fact]
    public void ヒロインモードがあるときだけ女の子の声をURLに入れる()
    {
        var standard = HeroineVoices.Parse("rena:standard");
        Assert.Equal(BaseUri + "?modes=normal,heroine&hvoice=rena:standard",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], heroineVoices: standard));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], heroineVoices: standard));
        // 既定の声(めたん)なら付けない
        Assert.Equal(BaseUri + "?modes=normal,heroine",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], heroineVoices: HeroineVoices.Parse(null)));
    }

    [Fact]
    public void URL管理で女の子の声だけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,heroine&hearts=rena:3");
        Assert.Equal("metan", ShareLinks.HeroineVoicesOf(link)["rena"].Id);   // 指定なしはオリジナルの声
        var list = ShareLinkList.Empty.Add(link).SetHeroineVoices(link.Id, new Dictionary<string, HeroineVoice>());
        Assert.Equal("modes=normal,heroine&hearts=rena:3&hvoice=zundamon:standard,hiyori:standard,rena:standard,mitsuki:standard,miu:standard", list.Find(link.Id)!.Query);
        Assert.Empty(ShareLinks.HeroineVoicesOf(list.Find(link.Id)!));
        Assert.Equal(link.Query, list.SetHeroineVoices(link.Id, HeroineVoices.Parse("rena:metan")).Find(link.Id)!.Query);
    }

    [Fact]
    public void 声を選べる子はすべてのセリフの声がそろっている()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        foreach (var v in HeroineVoices.All)
        {
            var h = HeroineCatalog.Find(v.HeroineId)!;
            var paths = new List<string> { v.Intro, v.Select };
            paths.AddRange(Enumerable.Range(1, Heroine.MaxHearts).Select(v.Reaction));
            paths.AddRange(Enumerable.Range(0, h.ConfessionLines.Count).Select(v.Confession));
            paths.AddRange(Enumerable.Range(0, h.LossLines.Count).Select(v.Loss));       // 負けたときの一言
            paths.AddRange(Enumerable.Range(0, h.MaxWinLines.Count).Select(v.MaxWin));   // 好感度 MAX で勝ったときの一言
            foreach (var path in paths)
                Assert.True(File.Exists(Path.Combine(root, path)), $"{h.Name}の{v.Name}の声 {path} が無い");
        }
    }

    [Fact]
    public void どの子にも負けたときと好感度MAXで勝ったときの一言が5つずつある()
    {
        foreach (var id in new[] { "rena", "hiyori", "zundamon", "mitsuki", "miu" })
        {
            var h = HeroineCatalog.Find(id)!;
            Assert.Equal(5, h.LossLines.Count);
            Assert.Equal(5, h.MaxWinLines.Count);
            Assert.Equal(5, h.LossLines.Distinct().Count());
            Assert.Equal(5, h.MaxWinLines.Distinct().Count());
        }

    }

    [Fact]
    public void 勝敗の一言はランダムに選び前と同じものは続けない()
    {
        Assert.Null(HeroineLines.Pick(0, null));
        Assert.Equal(0, HeroineLines.Pick(1, 0));
        var random = new Random(1);
        int? prev = null;
        var seen = new HashSet<int>();
        for (int i = 0; i < 200; i++)
        {
            int n = HeroineLines.Pick(5, prev, random)!.Value;
            Assert.InRange(n, 0, 4);
            Assert.NotEqual(prev, n);
            seen.Add(n);
            prev = n;
        }
        Assert.Equal(5, seen.Count);   // 5 つとも出る
    }

    [Fact]
    public void どの子にもオリジナルの声の枠があり準備中の声は選べない()
    {
        // 管理者画面には全員の声の枠を出す(玲奈と同じように、音声ができたらすぐ選べるように)
        Assert.All(HeroineCatalog.All, h => Assert.NotEmpty(HeroineVoices.SlotsFor(h.Id)));
        foreach (var v in HeroineVoices.Slots.Where(v => !v.Ready))
        {
            // まだ音声の無い声は、選べる声にも既定の声にも入らず、URL で指定しても標準の声のまま
            Assert.DoesNotContain(v, HeroineVoices.For(v.HeroineId));
            Assert.Null(HeroineVoices.DefaultFor(v.HeroineId));
            Assert.False(HeroineVoices.Parse($"{v.HeroineId}:{v.Id}").ContainsKey(v.HeroineId));
            Assert.Null(v.Credit);
        }
        // 音声のある声はクレジットがある
        Assert.All(HeroineVoices.All, v => Assert.False(string.IsNullOrEmpty(v.Credit)));
    }
}
