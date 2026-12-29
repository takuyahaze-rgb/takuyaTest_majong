using System.Web;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>対局中の BGM(管理者が URL の設定 bgm= で選ぶ)。</summary>
public class BgmSettingsTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void BGMをURLの設定から決める()
    {
        Assert.Equal("kimidake", BgmSettings.Parse("kimidake").Id);
        Assert.Equal("kimidake", BgmSettings.Parse(" KimiDake ").Id);
        Assert.Same(BgmSettings.None, BgmSettings.Parse(null));      // 指定なしはなし
        Assert.Same(BgmSettings.None, BgmSettings.Parse("unknown")); // 知らない曲もなし
        Assert.True(BgmSettings.IsNone(BgmSettings.None));
        Assert.Null(BgmSettings.None.File);
    }

    [Fact]
    public void BGMはなしでなければURLに入れる()
    {
        var track = BgmSettings.Parse("kimidake");
        Assert.Equal(BaseUri + "?bgm=kimidake", GameModes.ShareUrl(BaseUri, [GameMode.Normal], bgm: track));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], bgm: BgmSettings.None));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal]));
    }

    [Fact]
    public void URL管理でBGMだけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,battle&voice=zundamon");
        var list = ShareLinkList.Empty.Add(link).SetBgm(link.Id, BgmSettings.Parse("kimidake"));
        Assert.Equal("modes=normal,battle&voice=zundamon&bgm=kimidake", list.Find(link.Id)!.Query);
        Assert.Equal("kimidake", ShareLinks.BgmOf(list.Find(link.Id)!).Id);
        // なしに戻すと bgm= を外す
        Assert.Equal(link.Query, list.SetBgm(link.Id, BgmSettings.None).Find(link.Id)!.Query);
        Assert.Same(BgmSettings.None, ShareLinks.BgmOf(link));
    }

    [Fact]
    public void 発行したURLを開くと一覧のBGMを使う()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "bgm=kimidake");
        var merged = ShareLinks.Merge(HttpUtility.ParseQueryString("?t=abc234defg&bgm=none"), link);
        Assert.Equal("kimidake", BgmSettings.Parse(merged["bgm"]).Id);   // URL に書き足しても一覧の設定が勝つ
    }

    [Fact]
    public void BGMの曲がwwwrootにある()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        Assert.Contains(BgmSettings.All, t => t.File is not null);
        Assert.Equal(BgmSettings.All.Count, BgmSettings.All.Select(t => t.Id).Distinct().Count());   // 名前が重ならない
        foreach (var t in BgmSettings.All.Where(t => t.File is not null))
            Assert.True(File.Exists(Path.Combine(root, t.File!)), $"見つかりません: wwwroot/{t.File}");
    }
}
