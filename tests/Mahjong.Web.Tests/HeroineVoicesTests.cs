using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>女の子の声(管理者が URL の設定 hvoice= で選ぶ)。</summary>
public class HeroineVoicesTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void 女の子の声をURLの設定で読み書きする()
    {
        var voices = HeroineVoices.Parse("rena:metan, miu:metan,xyz:metan,mitsuki:abc");
        Assert.Single(voices);                       // めたんの声は玲奈だけ。知らない子・声は標準
        Assert.Equal("四国めたん", voices["rena"].Name);
        Assert.Equal("rena:metan", HeroineVoices.ToQuery(voices));
        Assert.Empty(HeroineVoices.Parse(null));
        Assert.Equal("", HeroineVoices.ToQuery(new Dictionary<string, HeroineVoice>()));
        Assert.Single(HeroineVoices.For("rena"));
        Assert.Empty(HeroineVoices.For("miu"));
    }

    [Fact]
    public void ヒロインモードがあるときだけ女の子の声をURLに入れる()
    {
        var voices = HeroineVoices.Parse("rena:metan");
        Assert.Equal(BaseUri + "?modes=normal,heroine&hvoice=rena:metan",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], heroineVoices: voices));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], heroineVoices: voices));
    }

    [Fact]
    public void URL管理で女の子の声だけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,heroine&hearts=rena:3");
        var list = ShareLinkList.Empty.Add(link).SetHeroineVoices(link.Id, HeroineVoices.Parse("rena:metan"));
        Assert.Equal("modes=normal,heroine&hearts=rena:3&hvoice=rena:metan", list.Find(link.Id)!.Query);
        Assert.Equal("metan", ShareLinks.HeroineVoicesOf(list.Find(link.Id)!)["rena"].Id);
        Assert.Equal(link.Query, list.SetHeroineVoices(link.Id, new Dictionary<string, HeroineVoice>()).Find(link.Id)!.Query);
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
            foreach (var path in paths)
                Assert.True(File.Exists(Path.Combine(root, path)), $"{h.Name}の{v.Name}の声 {path} が無い");
        }
    }
}
