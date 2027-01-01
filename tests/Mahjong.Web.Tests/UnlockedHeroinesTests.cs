using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者が URL の設定(heroines=)で解放した女の子だけを遊べるようにする。</summary>
public class UnlockedHeroinesTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void 指定が無ければ全員遊べる()
    {
        Assert.Equal(HeroineCatalog.All, GameModes.ParseHeroines(null));
        Assert.Equal(HeroineCatalog.All, GameModes.ParseHeroines(""));
        Assert.Equal(HeroineCatalog.All, GameModes.ParseHeroines("xyz"));   // 知らない子だけなら全員
    }

    [Fact]
    public void 解放した子だけを紹介の順に読む()
    {
        var list = GameModes.ParseHeroines("miu, rena,xyz");
        Assert.Equal(["rena", "miu"], list.Select(h => h.Id));
    }

    [Fact]
    public void 全員を解放したときはURLに付けない()
    {
        Assert.Equal("", GameModes.ToHeroinesQuery(HeroineCatalog.All.Select(h => h.Id)));
        Assert.Equal("", GameModes.ToHeroinesQuery([]));
        Assert.Equal("", GameModes.ToHeroinesQuery(null));
        Assert.Equal("rena,miu", GameModes.ToHeroinesQuery(["miu", "rena"]));
    }

    [Fact]
    public void ヒロインモードがあるときだけURLに入れる()
    {
        Assert.Equal(BaseUri + "?modes=normal,heroine&heroines=rena",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], heroines: ["rena"]));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], heroines: ["rena"]));
        Assert.Equal(BaseUri + "?mode=heroine", GameModes.ShareUrl(BaseUri, [GameMode.Heroine], heroines: HeroineCatalog.All.Select(h => h.Id)));
    }

    [Fact]
    public void URL管理で解放する子だけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "mode=heroine&hearts=rena:3");
        Assert.Equal(HeroineCatalog.All.Select(h => h.Id), ShareLinks.HeroinesOf(link));
        var list = ShareLinkList.Empty.Add(link).SetHeroines(link.Id, ["rena", "hiyori"]);
        Assert.Equal("mode=heroine&hearts=rena:3&heroines=hiyori,rena", list.Find(link.Id)!.Query);
        Assert.Equal(["hiyori", "rena"], ShareLinks.HeroinesOf(list.Find(link.Id)!));
        // 全員に戻したら heroines= を外す
        Assert.Equal(link.Query, list.SetHeroines(link.Id, HeroineCatalog.All.Select(h => h.Id)).Find(link.Id)!.Query);
    }
}
