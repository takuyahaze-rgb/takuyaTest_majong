using System.Web;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>場面ごとの BGM(管理者が URL の設定 bgm=・cbgm=・mbgm=・hbgm= で選ぶ)。</summary>
public class BgmSettingsTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void 場面ごとの既定はオリジナルの曲()
    {
        Assert.Equal("kimidake", BgmSettings.Default(BgmScene.Game).Id);
        Assert.Equal("sunrise", BgmSettings.Default(BgmScene.Result).Id);
        Assert.Equal("orion", BgmSettings.Default(BgmScene.ModeSelect).Id);
        Assert.Equal("yoake", BgmSettings.Default(BgmScene.HeroineHome).Id);
        Assert.All(Enum.GetValues<BgmScene>(), s => Assert.NotNull(BgmSettings.Default(s).File));
    }

    [Fact]
    public void BGMをURLの設定から決める()
    {
        Assert.Equal("kimidake", BgmSettings.Parse(BgmScene.Game, null).Id);         // 指定なしは既定
        Assert.Equal("kimidake", BgmSettings.Parse(BgmScene.Game, "unknown").Id);    // 知らない曲も既定
        Assert.Same(BgmSettings.None, BgmSettings.Parse(BgmScene.Game, "none"));     // なし
        Assert.Equal("sunrise", BgmSettings.Parse(BgmScene.Game, " Sunrise ").Id);  // ほかの場面の曲も選べる

        var all = BgmSettings.ParseAll(HttpUtility.ParseQueryString("bgm=none&cbgm=kimidake"));
        Assert.Same(BgmSettings.None, all[BgmScene.Game]);
        Assert.Equal("kimidake", all[BgmScene.Result].Id);
        Assert.Equal("orion", all[BgmScene.ModeSelect].Id);
        Assert.Equal("yoake", all[BgmScene.HeroineHome].Id);
    }

    [Fact]
    public void 既定の曲ならURLに付けず使う場面だけ付ける()
    {
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], bgms: BgmSettings.Defaults));
        var changed = new Dictionary<BgmScene, BgmTrack>
        {
            [BgmScene.Game] = BgmSettings.None,
            [BgmScene.Result] = BgmSettings.Find("kimidake")!,
            [BgmScene.ModeSelect] = BgmSettings.None,
            [BgmScene.HeroineHome] = BgmSettings.None,
        };
        // 通常モードだけ: モード選択画面(モードが 1 つ)・ヒロインのメイン画面は使わないので付けない
        Assert.Equal(BaseUri + "?bgm=none&cbgm=kimidake", GameModes.ShareUrl(BaseUri, [GameMode.Normal], bgms: changed));
        Assert.Equal(BaseUri + "?modes=normal,heroine&bgm=none&cbgm=kimidake&mbgm=none&hbgm=none",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], bgms: changed));
    }

    [Fact]
    public void URL管理で場面のBGMだけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,heroine&voice=standard");
        Assert.Equal("kimidake", ShareLinks.BgmOf(link, BgmScene.Game).Id);   // 付いていなければ既定
        var list = ShareLinkList.Empty.Add(link).SetBgm(link.Id, BgmScene.HeroineHome, BgmSettings.None);
        Assert.Equal("modes=normal,heroine&voice=standard&hbgm=none", list.Find(link.Id)!.Query);
        Assert.Same(BgmSettings.None, ShareLinks.BgmOf(list.Find(link.Id)!, BgmScene.HeroineHome));
        // 既定の曲に戻すと外す
        Assert.Equal(link.Query, list.SetBgm(link.Id, BgmScene.HeroineHome, BgmSettings.Default(BgmScene.HeroineHome)).Find(link.Id)!.Query);
    }

    [Fact]
    public void 発行したURLを開くと一覧のBGMを使う()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "bgm=none");
        var merged = ShareLinks.Merge(HttpUtility.ParseQueryString("?t=abc234defg&bgm=kimidake"), link);
        Assert.Same(BgmSettings.None, BgmSettings.Parse(BgmScene.Game, merged["bgm"]));   // URL に書き足しても一覧の設定が勝つ
    }

    [Fact]
    public void 使う場面はモードで決まる()
    {
        Assert.Equal([BgmScene.Game, BgmScene.Result], BgmSceneUi.ScenesFor([GameMode.Normal]).Select(s => s.Scene));
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.ModeSelect],
            BgmSceneUi.ScenesFor([GameMode.Normal, GameMode.Battle]).Select(s => s.Scene));
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.HeroineHome], BgmSceneUi.ScenesFor([GameMode.Heroine]).Select(s => s.Scene));
    }

    [Fact]
    public void BGMの曲がwwwrootにある()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        Assert.Equal(BgmSettings.All.Count, BgmSettings.All.Select(t => t.Id).Distinct().Count());   // 名前が重ならない
        Assert.Equal(BgmSettings.Scenes.Count, BgmSettings.Scenes.Select(s => s.Key).Distinct().Count());
        foreach (var t in BgmSettings.All.Where(t => t.File is not null))
            Assert.True(File.Exists(Path.Combine(root, t.File!)), $"見つかりません: wwwroot/{t.File}");
    }
}

/// <summary>BGM の部品の使い回し(場面が戻ったら続きから流す)。</summary>
public class BgmDeckTests
{
    [Fact]
    public void 場面が戻ったら同じ部品の続きから流す()
    {
        var deck = new BgmDeck(4);
        var game = deck.Select("game.mp3");
        Assert.True(game.Load);
        var result = deck.Select("result.mp3");
        Assert.True(result.Load);
        Assert.NotEqual(game.Index, result.Index);
        var back = deck.Select("game.mp3");     // 次の局で対局の曲に戻る
        Assert.False(back.Load);                // 読み込み直さない(続きから)
        Assert.Equal(game.Index, back.Index);
        Assert.Equal(game.Index, deck.Active);
    }

    [Fact]
    public void 部品が足りなければいちばん前に使った部品に入れる()
    {
        var deck = new BgmDeck(2);
        var a = deck.Select("a.mp3");
        var b = deck.Select("b.mp3");
        deck.Select("a.mp3");                   // a を使ったので、いちばん前は b
        var c = deck.Select("c.mp3");
        Assert.True(c.Load);
        Assert.Equal(b.Index, c.Index);
        Assert.Equal("a.mp3", deck.SourceOf(a.Index));
    }

    [Fact]
    public void 止めても曲は残る()
    {
        var deck = new BgmDeck(2);
        var a = deck.Select("a.mp3");
        deck.Stop();
        Assert.Null(deck.Active);
        Assert.Equal("a.mp3", deck.SourceOf(a.Index));
        Assert.False(deck.Select("a.mp3").Load);
    }
}
