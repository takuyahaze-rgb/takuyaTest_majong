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
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.NormalHome], BgmSceneUi.ScenesFor([GameMode.Normal]).Select(s => s.Scene));
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.ModeSelect, BgmScene.NormalHome, BgmScene.BattleHome],
            BgmSceneUi.ScenesFor([GameMode.Normal, GameMode.Battle]).Select(s => s.Scene));
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.HeroineHome], BgmSceneUi.ScenesFor([GameMode.Heroine]).Select(s => s.Scene));
        Assert.Equal([BgmScene.Game, BgmScene.Result, BgmScene.BattleHome], BgmSceneUi.ScenesFor([GameMode.Battle]).Select(s => s.Scene));
    }

    [Fact]
    public void 通常モードとオンライン対戦のメイン画面の既定はオリジナルの曲()
    {
        Assert.Equal("obtain", BgmSettings.Default(BgmScene.NormalHome).Id);
        Assert.Equal("come_again", BgmSettings.Default(BgmScene.BattleHome).Id);
        var bgms = BgmSettings.ParseAll(HttpUtility.ParseQueryString("nbgm=none&obgm=sunrise"));
        Assert.True(BgmSettings.IsNone(bgms[BgmScene.NormalHome]));
        Assert.Equal("sunrise", bgms[BgmScene.BattleHome].Id);
    }

    [Fact]
    public void 発行するURLに通常モードとオンライン対戦の曲が入る()
    {
        var bgms = BgmSettings.Defaults.ToDictionary(kv => kv.Key, kv => kv.Value);
        bgms[BgmScene.NormalHome] = BgmSettings.None;
        bgms[BgmScene.BattleHome] = BgmSettings.Find("kimidake")!;
        Assert.Equal("https://x/?modes=normal,battle&nbgm=none&obgm=kimidake", GameModes.ShareUrl("https://x/", [GameMode.Normal, GameMode.Battle], bgms: bgms));
        Assert.Equal("https://x/?mode=heroine", GameModes.ShareUrl("https://x/", [GameMode.Heroine], bgms: bgms));   // 使わない場面の曲は付けない
    }

    [Fact]
    public void 管理者画面ではその場面のフォルダの曲だけを並べる()
    {
        Assert.Equal(["none", "kimidake"], BgmSettings.TracksFor(BgmScene.Game).Select(t => t.Id));
        Assert.Equal(["none", "sunrise"], BgmSettings.TracksFor(BgmScene.Result).Select(t => t.Id));
        Assert.Equal(["none", "orion"], BgmSettings.TracksFor(BgmScene.ModeSelect).Select(t => t.Id));
        Assert.Equal(["none", "obtain"], BgmSettings.TracksFor(BgmScene.NormalHome).Select(t => t.Id));
        Assert.Equal(["none", "come_again"], BgmSettings.TracksFor(BgmScene.BattleHome).Select(t => t.Id));
        // 全曲から選ぶ
        Assert.Equal(BgmSettings.All, BgmSettings.TracksFor(BgmScene.Game, all: true));
        Assert.True(BgmSettings.HasMoreTracks(BgmScene.Game));
        // ヒロインのメイン画面も、そのフォルダ(HerionMode_Main)の曲だけ。全曲からも選べる
        Assert.Equal(["none", "yoake"], BgmSettings.TracksFor(BgmScene.HeroineHome).Select(t => t.Id));
        Assert.True(BgmSettings.HasMoreTracks(BgmScene.HeroineHome));
        // フォルダの無い場面が無い(どの場面もフォルダの曲だけを最初に並べる)
        Assert.All(BgmSettings.Scenes, s => Assert.NotNull(s.Folder));
    }

    [Fact]
    public void フォルダの外の曲を選んでいるか分かる()
    {
        Assert.True(BgmSettings.IsInFolder(BgmScene.Game, BgmSettings.Find("kimidake")!));
        Assert.True(BgmSettings.IsInFolder(BgmScene.Game, BgmSettings.None));
        Assert.False(BgmSettings.IsInFolder(BgmScene.Game, BgmSettings.Find("sunrise")!));
    }

    [Fact]
    public void どの場面の既定の曲もその場面のフォルダにある()
    {
        foreach (var s in BgmSettings.Scenes.Where(s => s.Folder is not null))
            Assert.Equal(s.Folder, BgmSettings.Default(s.Scene).Folder);
    }

    [Fact]
    public void 曲の素材フォルダは素材のBGMフォルダにある()
    {
        string bgmRoot = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "BGM");
        if (!Directory.Exists(bgmRoot)) return;   // 素材フォルダはリポジトリに入れていない(GitHub Actions では確かめない)
        foreach (var t in BgmSettings.All.Where(t => t.Folder is not null))
            Assert.True(Directory.Exists(Path.Combine(bgmRoot, t.Folder!)), $"見つかりません: BGM/{t.Folder}");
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

/// <summary>女の子ごとの告白の場面の BGM(管理者が URL の設定 lbgm= で選ぶ)。</summary>
public class LoveBgmTests
{
    [Fact]
    public void 既定は玲奈がオリジナルの曲_ずんだもんは夜が明けたら_ほかの子はなし()
    {
        var bgms = LoveBgm.Parse(null);
        Assert.Equal("margaret", bgms["rena"].Id);
        Assert.Equal("yoake", bgms["zundamon"].Id);
        foreach (var h in HeroineCatalog.All.Where(h => h.Id is not ("rena" or "zundamon"))) Assert.True(BgmSettings.IsNone(bgms[h.Id]));
        Assert.Equal(HeroineCatalog.All.Count, bgms.Count);
        Assert.Null(LoveBgm.TrackOf(bgms, "mitsuki"));
        Assert.Equal("sounds/bgm/margaret_wo_mitsumete.mp3", LoveBgm.TrackOf(bgms, "rena")?.File);
    }

    [Fact]
    public void URLで子ごとに変えられて知らない子や曲は無視する()
    {
        var bgms = LoveBgm.Parse("rena:none, mitsuki:margaret,nobody:kimidake,hiyori:unknown");
        Assert.True(BgmSettings.IsNone(bgms["rena"]));
        Assert.Equal("margaret", bgms["mitsuki"].Id);
        Assert.True(BgmSettings.IsNone(bgms["hiyori"]));   // 知らない曲は既定(なし)
        Assert.False(bgms.ContainsKey("nobody"));
    }

    [Fact]
    public void 既定と同じ子はURLに入れない()
    {
        Assert.Equal("", LoveBgm.ToQuery(LoveBgm.Parse(null)));
        var bgms = LoveBgm.Parse(null).ToDictionary(kv => kv.Key, kv => kv.Value);
        bgms["rena"] = BgmSettings.None;
        bgms["miu"] = BgmSettings.Find("sunrise")!;
        Assert.Equal("rena:none,miu:sunrise", LoveBgm.ToQuery(bgms));
        Assert.Equal("none", LoveBgm.Parse(LoveBgm.ToQuery(bgms))["rena"].Id);
    }

    [Fact]
    public void 発行するURLにはヒロインモードがあるときだけ入る()
    {
        var bgms = new Dictionary<string, BgmTrack> { ["rena"] = BgmSettings.None };
        Assert.Equal("https://x/?mode=heroine&lbgm=rena:none",
            GameModes.ShareUrl("https://x/", [GameMode.Heroine], loveBgms: bgms));
        Assert.Equal("https://x/", GameModes.ShareUrl("https://x/", [GameMode.Normal], loveBgms: bgms));
        Assert.Equal("https://x/?mode=heroine", GameModes.ShareUrl("https://x/", [GameMode.Heroine], loveBgms: LoveBgm.Parse(null)));
    }

    [Fact]
    public void URL管理で告白の曲だけを変えられる()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "mode=heroine&hearts=rena:3");
        var bgms = ShareLinks.LoveBgmsOf(link).ToDictionary(kv => kv.Key, kv => kv.Value);
        bgms["mitsuki"] = BgmSettings.Find("margaret")!;
        var changed = new ShareLinkList([link]).SetLoveBgms(link.Id, bgms).Links[0];
        Assert.Equal("mode=heroine&hearts=rena:3&lbgm=mitsuki:margaret", changed.Query);
        Assert.Equal("margaret", ShareLinks.LoveBgmsOf(changed)["mitsuki"].Id);
        // 既定に戻すと設定から外れる
        bgms["mitsuki"] = BgmSettings.None;
        Assert.Equal("mode=heroine&hearts=rena:3", new ShareLinkList([changed]).SetLoveBgms(link.Id, bgms).Links[0].Query);
    }

    [Fact]
    public void 告白の曲のファイルがある()
    {
        var root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        Assert.True(File.Exists(Path.Combine(root, LoveBgm.Default("rena").File!)));
        Assert.True(File.Exists(Path.Combine(root, LoveBgm.Default("zundamon").File!)));
    }
}

/// <summary>告白の曲を管理者画面に並べるとき(その子のフォルダの曲だけ。全曲からも選べる)。</summary>
public class LoveBgmFolderTests
{
    [Fact]
    public void その子のフォルダの曲だけを並べる()
    {
        Assert.Equal("LoveScene/Rena", LoveBgm.Folder("rena"));
        Assert.Equal("LoveScene/Mitsuki", LoveBgm.Folder("mitsuki"));
        Assert.Equal(["none", "margaret"], LoveBgm.TracksFor("rena").Select(t => t.Id));
        Assert.Equal(["none"], LoveBgm.TracksFor("mitsuki").Select(t => t.Id));   // 曲を用意していない子は「なし」だけ
        Assert.Equal(["none", "yoake"], LoveBgm.TracksFor("zundamon").Select(t => t.Id));   // ずんだもんは既定の「夜が明けたら」も並べる
        Assert.Equal("yoake", LoveBgm.Default("zundamon").Id);
        Assert.Equal(BgmSettings.All, LoveBgm.TracksFor("mitsuki", all: true));
    }

    [Fact]
    public void フォルダの外の曲を選んでいるか分かる()
    {
        Assert.True(LoveBgm.IsInFolder("rena", BgmSettings.Find("margaret")!));
        Assert.True(LoveBgm.IsInFolder("mitsuki", BgmSettings.None));
        Assert.False(LoveBgm.IsInFolder("mitsuki", BgmSettings.Find("margaret")!));
    }

    [Fact]
    public void どの子の既定の曲もその子のフォルダにある()
    {
        foreach (var h in HeroineCatalog.All) Assert.True(LoveBgm.IsInFolder(h.Id, LoveBgm.Default(h.Id)), h.Id);
    }
}
