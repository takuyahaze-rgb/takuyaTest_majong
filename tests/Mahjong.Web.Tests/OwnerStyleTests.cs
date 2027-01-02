using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者が「自分の画面」と「参加者の画面」を別々に決める設定(アイコン・掛け声・役の声・吹き出しのスタンプ・キャラクタースタンプ)。</summary>
public class OwnerStyleTests
{
    private static OwnerStyle Both(OwnerSide mine, OwnerSide others) => new(mine, others);

    [Fact]
    public void 端末に保存した形から読み戻せる_壊れた値は捨てる()
    {
        var style = Both(new OwnerSide("standard", "zundamon", true, ["zundamon_2", "rena_1"], ["zundamon", "rena"]),
                         new OwnerSide(null, "metan", false, [], null));
        Assert.Equal(style, OwnerStyle.Parse(style.Format()));
        foreach (var s in new[] { OwnerStyle.None, Both(new OwnerSide(Stamps: []), OwnerSide.None), Both(OwnerSide.None, new OwnerSide(Icons: [])) })
            Assert.Equal(s, OwnerStyle.Parse(s.Format()));
        Assert.Equal(Both(OwnerSide.None, new OwnerSide(Stamps: ["rena_1"])), OwnerStyle.Parse("m.v=;o.c=rena_1,nobody,hello"));   // 知らない ID・文字のスタンプは捨てる
        Assert.Equal(Both(new OwnerSide(Icons: ["miu"]), OwnerSide.None), OwnerStyle.Parse("m.v=<bad>;m.i=miu,nobody"));
        Assert.Equal(OwnerStyle.None, OwnerStyle.Parse(null));
    }

    [Fact]
    public void AIサポートは自分の画面と参加者の画面で別々_決めていなければいつもどおり()
    {
        var style = Both(new OwnerSide(AiSupport: true), new OwnerSide(AiSupport: false));
        Assert.Equal(style, OwnerStyle.Parse(style.Format()));
        Assert.Contains("m.ai=on", style.Format());
        Assert.True(style.Style!.AiSupport);
        Assert.False(style.Shared!.AiSupport);
        Assert.Null(OwnerStyle.None.Shared);
        // 自分の席が先、無ければほかの席、どれも決めていなければいつもどおり
        Assert.False(OwnerStyles.AiSupportOn(true, [null, style.Shared]));
        Assert.True(OwnerStyles.AiSupportOn(false, [style.Style, style.Shared]));
        Assert.True(OwnerStyles.AiSupportOn(true, [null, null]));
        Assert.False(OwnerStyles.AiSupportOn(false, [null, null]));
        // AI サポートだけ決めても送る(null にしない)
        Assert.Equal(new SeatStyle(AiSupport: false), new SeatStyle(AiSupport: false).Normalize());
    }

    [Fact]
    public void 前の形は_みんなにもを両方の画面に_自分のみは参加者の画面を使えないにする()
    {
        // 前の形(vs=;v=;…): みんなにも = 両方、自分のみ = 自分の画面だけ(参加者は使えない・声は変えない)
        Assert.Equal(Both(new OwnerSide("standard", TextStamps: true, Stamps: ["rena_1"]), new OwnerSide("standard", TextStamps: false, Stamps: [])),
            OwnerStyle.Parse("vs=e;v=standard;ts=m;cs=m;c=rena_1"));
        Assert.Equal(Both(new OwnerSide("metan", Icons: ["rena"]), new OwnerSide(Icons: ["rena"])),
            OwnerStyle.Parse("vs=m;v=metan;is=e;i=rena"));
        // その前の形(h=;v=;y=;t=;c=;s=): s= の項目はみんなにも、ほかの選んでいた項目は自分のみ
        Assert.Equal(Both(new OwnerSide("standard"), new OwnerSide("standard")), OwnerStyle.Parse("h=rena;v=standard;y=;s=1"));
        Assert.Equal(Both(new OwnerSide("standard", "metan", true, ["rena_1"]), new OwnerSide(null, "metan", true, [])),
            OwnerStyle.Parse("h=;v=standard;y=metan;t=on;c=rena_1;s=y,t"));
        Assert.Equal(OwnerStyle.None, OwnerStyle.Parse("h=;v=;y=;t=off;c=;s=t"));   // 前の「しない」は初期設定
    }

    [Fact]
    public void 自分の画面と参加者の画面は別々_参加者のスタンプを減らしても自分は使える()
    {
        var style = Both(new OwnerSide("standard", "zundamon", true, ["rena_1", "zundamon_1"], ["rena"]),
                         new OwnerSide(TextStamps: false, Stamps: [], Icons: []));
        Assert.Equal(new SeatStyle("standard", "zundamon", true, ["rena_1", "zundamon_1"], ["rena"]), style.Style);
        Assert.Equal(new SeatStyle(null, null, false, [], []), style.Shared);   // 声は送らず、スタンプ・アイコンは「使えない」
        Assert.Null(OwnerStyle.None.Style);
        Assert.Null(OwnerStyle.None.Shared);
        Assert.Null(Both(new OwnerSide("standard"), OwnerSide.None).Shared);   // 自分の画面だけ決めたら何も送らない
        Assert.Null(Both(OwnerSide.None, new OwnerSide("standard")).Style);
    }

    [Fact]
    public void 初期設定から選び始めると_URLの設定で使えるものを選んでおく()
    {
        string[] usualStamps = ["zundamon_1", "zundamon_2"];
        var s = OwnerSide.None.ChooseStamps(true, usualStamps);
        Assert.Equal(["zundamon_1", "zundamon_2"], s.Stamps);
        Assert.Equal(["zundamon_2"], s.ToggleStamp("zundamon_1").Stamps);
        Assert.Null(s.ChooseStamps(false, usualStamps).Stamps);
        Assert.Equal(["zundamon_2"], s.ToggleStamp("zundamon_1").ChooseStamps(true, usualStamps).Stamps);   // 選んでいるものはそのまま
        Assert.Equal([], OwnerSide.None.ToggleStamp("hello").Stamps!);   // 文字のスタンプ・知らない ID は入らない
        Assert.True(s.Unlocks("zundamon_1"));
        Assert.False(OwnerSide.None.Unlocks("zundamon_1"));

        var i = OwnerSide.None.ChooseIcons(true, ["zundamon"]);
        Assert.Equal(["zundamon"], i.Icons);
        Assert.Equal(["zundamon", "rena"], i.ToggleIcon("rena").Icons);   // 並びはアイコンの順
        Assert.True(i.HasIcon("zundamon"));
        Assert.Equal([], i.ToggleIcon("zundamon").Icons!);

        var style = OwnerStyle.None.WithSide(true, s);
        Assert.Equal(s, style.Side(true));
        Assert.Equal(OwnerSide.None, style.Side(false));
    }

    [Fact]
    public void スタンプとアイコンは管理者が決めたものが_URLの設定の代わりになる()
    {
        // 誰も決めていなければ URL の設定のまま
        SeatStyle?[] none = [null, new SeatStyle("standard"), null, null];
        Assert.False(OwnerStyles.TextStampsOn(false, none));
        Assert.True(OwnerStyles.TextStampsOn(true, none));
        Assert.Equal(new HashSet<string> { "zundamon_1", "zundamon_2" }, OwnerStyles.CharacterStampsOn(["zundamon_1", "zundamon_2"], none));
        Assert.Equal(["zundamon", "rena"], OwnerStyles.IconsOn(["zundamon", "rena"], none).Select(i => i.Id));
        // 参加者の画面を「使えない」にしたら、ほかの人は URL で使えても使えない
        var style = Both(new OwnerSide(TextStamps: true, Stamps: ["rena_1"], Icons: ["rena"]), new OwnerSide(TextStamps: false, Stamps: [], Icons: []));
        SeatStyle?[] guest = [null, style.Shared, null, null];
        Assert.False(OwnerStyles.TextStampsOn(true, guest));
        Assert.Empty(OwnerStyles.CharacterStampsOn(["zundamon_1", "zundamon_2"], guest));
        Assert.Empty(OwnerStyles.IconsOn(["zundamon"], guest));
        // 管理者自身(自分の席が先)は自分の画面のもの
        SeatStyle?[] owner = [style.Style, null, null, null];
        Assert.True(OwnerStyles.TextStampsOn(false, owner));
        Assert.Equal(new HashSet<string> { "rena_1" }, OwnerStyles.CharacterStampsOn([], owner));
        Assert.Equal(["rena"], OwnerStyles.IconsOn([], owner).Select(i => i.Id));
        // 参加者の画面で選んだものは、ほかの人も使える
        var shared = Both(OwnerSide.None, new OwnerSide(TextStamps: true, Stamps: ["rena_1"], Icons: ["miu"]));
        SeatStyle?[] all = [null, shared.Shared, null, null];
        Assert.True(OwnerStyles.TextStampsOn(false, all));
        Assert.Equal(new HashSet<string> { "rena_1" }, OwnerStyles.CharacterStampsOn([], all));
        Assert.Equal(["miu"], OwnerStyles.IconsOn([], all).Select(i => i.Id));
    }

    [Fact]
    public void 自分の席に出すアイコンは_いま選べるものだけ()
    {
        var available = OwnerStyles.IconsOn(["zundamon"], []);
        Assert.Equal("zundamon", OwnerStyles.IconOf("zundamon", available)?.Id);
        Assert.Null(OwnerStyles.IconOf("rena", available));   // 選んでいても、選べなくなったら出さない
        Assert.Null(OwnerStyles.IconOf(null, available));
    }

    [Fact]
    public void URLの選べるアイコンは知らないものを捨て_アイコンの順に並べる()
    {
        Assert.Equal(["zundamon", "rena"], OwnerIcons.ParseAllowed("zundamon,nobody,rena"));
        Assert.Empty(OwnerIcons.ParseAllowed(null));
        Assert.Equal("zundamon,rena", OwnerIcons.ToQuery(["zundamon", "rena", "x"]));
        Assert.Empty(OwnerIcons.DefaultAllowed);   // ずんだもんのアイコンも最初は選ばない(おでかけモードで手に入れる)
        string url = GameModes.ShareUrl("https://example/", [GameMode.Normal], icons: ["zundamon"]);
        Assert.Equal("https://example/?icons=zundamon", url);
        Assert.Equal("https://example/", GameModes.ShareUrl("https://example/", [GameMode.Normal], icons: []));
    }

    [Fact]
    public void アイコンは女の子とずんだもん_画像がそろっている()
    {
        Assert.Equal(HeroineCatalog.All.Select(h => h.Id), OwnerIcons.All.Select(i => i.Id));   // ずんだもんもヒロイン(ゲスト)の 1 人
        Assert.Equal("ずんだもん", OwnerIcons.Find("zundamon")!.Name);
        Assert.Null(OwnerIcons.Find("nobody"));
        string root = Path.GetDirectoryName(typeof(OwnerStyleTests).Assembly.Location)!;
        while (!File.Exists(Path.Combine(root, "Mahjong.sln"))) root = Path.GetDirectoryName(root)!;
        foreach (var icon in OwnerIcons.All)
        {
            Assert.True(File.Exists(Path.Combine(root, "src", "Mahjong.Web", "wwwroot", icon.Icon)), icon.Icon);
            Assert.True(File.Exists(Path.Combine(root, "mahjong_heroine_icons", icon.Id + ".png")), icon.Id);   // 素材フォルダにも置く
            Assert.True(SeatStamp.IsValidId(icon.Id));
        }
    }

    [Fact]
    public void 自分の席は管理者なら自分の画面の設定_ほかの席は届いたもの()
    {
        var own = new OwnerStyle(new OwnerSide("standard"), OwnerSide.None);
        SeatStyle?[] shared = [null, new SeatStyle("metan"), null, null];
        Assert.Equal(new SeatStyle("standard"), OwnerStyles.Of(0, shared, isOwner: true, own));
        Assert.Null(OwnerStyles.Of(0, shared, isOwner: false, own));   // 合言葉が合わなければ使わない
        Assert.Equal(new SeatStyle("metan"), OwnerStyles.Of(1, shared, isOwner: false, own));
        Assert.Null(OwnerStyles.Of(5, shared, isOwner: true, own));
    }

    [Fact]
    public void 声を決めていなければいつもの声_知らない声もいつもの声()
    {
        var usual = VoiceSettings.Default;
        Assert.Equal(VoiceSettings.Standard, OwnerStyles.VoiceOf(new SeatStyle(Voice: "standard"), usual));
        Assert.Equal(usual, OwnerStyles.VoiceOf(null, usual));
        Assert.Equal(usual, OwnerStyles.VoiceOf(new SeatStyle(Voice: "nobody"), usual));
        Assert.Equal(VoiceSettings.Standard, OwnerStyles.YakuVoiceOf(new SeatStyle(YakuVoice: "standard"), usual));
    }

    [Fact]
    public void オートは自分の画面と参加者の画面で別々_出すときは選んだ強さ()
    {
        var usual = Mahjong.AI.AiLevel.Strongest;
        var mineShow = OwnerSide.None.WithAuto(OwnerAuto.Show, usual) with { AutoLevel = Mahjong.AI.AiLevel.Efficiency };
        var style = new OwnerStyle(mineShow, OwnerSide.None.WithAuto(OwnerAuto.Hide, usual));
        Assert.Equal(new SeatStyle(Auto: true, AutoLevel: 2), style.Style);   // 自分だけオートを使う
        Assert.Equal(new SeatStyle(Auto: false), style.Shared);              // 参加者は無くす(無くすときは強さを送らない)
        Assert.Null(new OwnerStyle(mineShow, OwnerSide.None).Shared);         // 自分の画面だけなら参加者には何も送らない
        Assert.Equal(Mahjong.AI.AiLevel.Efficiency, mineShow.WithAuto(OwnerAuto.Default, usual).AutoLevel);   // 初期設定に戻しても強さは覚えておく
        Assert.Null(new OwnerStyle(mineShow.WithAuto(OwnerAuto.Default, usual), OwnerSide.None).Style);
        Assert.Equal(style, OwnerStyle.Parse(style.Format()));
        // 両方の画面に同じオートを効かせていたころの形(as=・al=)は、両方の画面のオート
        var old = OwnerStyle.Parse("m.v=;o.v=;as=s;al=2");
        Assert.Equal((OwnerAuto.Show, Mahjong.AI.AiLevel.Efficiency), (old.Mine.Auto, old.Mine.AutoLevel));
        Assert.Equal((OwnerAuto.Show, Mahjong.AI.AiLevel.Efficiency), (old.Others.Auto, old.Others.AutoLevel));
        Assert.Equal(OwnerAuto.Hide, OwnerStyle.Parse("as=h;al=9").Others.Auto);
        Assert.Null(OwnerStyle.Parse("as=h;al=9").Mine.AutoLevel);   // 知らない強さは捨てる
        Assert.Equal(OwnerAuto.Default, OwnerStyle.Parse("vs=e;v=standard").Mine.Auto);   // 前の形(as= が無い)は初期設定

        // 管理者の端末: 自分の席(席 0)が先なので自分の画面のオート。参加者の端末: 管理者の席から届いた参加者の画面のオート
        SeatStyle?[] owner = [style.Style, null, null];
        Assert.True(OwnerStyles.AutoOn(owner));
        Assert.Equal(Mahjong.AI.AiLevel.Efficiency, OwnerStyles.AutoLevelOf(owner, usual));
        SeatStyle?[] guest = [null, style.Shared, null];
        Assert.False(OwnerStyles.AutoOn(guest));

        // 画面: 誰も決めていなければボタンを出し URL の強さ、決めた席があればそれ
        Assert.True(OwnerStyles.AutoOn([null, null]));
        Assert.False(OwnerStyles.AutoOn([null, new SeatStyle(Auto: false)]));
        Assert.Equal(usual, OwnerStyles.AutoLevelOf([null], usual));
        Assert.Equal(Mahjong.AI.AiLevel.Efficiency, OwnerStyles.AutoLevelOf([null, new SeatStyle(Auto: true, AutoLevel: 2)], usual));
        Assert.Equal(usual, OwnerStyles.AutoLevelOf([new SeatStyle(Auto: true, AutoLevel: 99)], usual));
    }
}

/// <summary>管理者の設定(実行する前のもの)が、自分の画面と参加者の画面に何を出すか。</summary>
public class OwnerPreviewTests
{
    [Fact]
    public void スタンプとアイコンは_初期設定はURLのまま_選んだらその画面だけ変わる()
    {
        var url = new[] { "zundamon_1" };
        Assert.Equal("zundamon_1", string.Join(",", OwnerPreview.CharacterStamps(OwnerSide.None, url)));
        Assert.Equal("zundamon_2,rena_1", string.Join(",", OwnerPreview.CharacterStamps(new OwnerSide(Stamps: ["rena_1", "zundamon_2"]), url)));
        Assert.Empty(OwnerPreview.CharacterStamps(new OwnerSide(Stamps: []), url));
        Assert.Equal(["zundamon"], OwnerPreview.Icons(OwnerSide.None, ["zundamon"]));
        Assert.Empty(OwnerPreview.Icons(new OwnerSide(Icons: []), ["zundamon"]));
        Assert.False(OwnerPreview.TextStamps(OwnerSide.None, byUrl: false));
        Assert.True(OwnerPreview.TextStamps(new OwnerSide(TextStamps: true), byUrl: false));
        Assert.False(OwnerPreview.TextStamps(new OwnerSide(TextStamps: false), byUrl: true));
    }

    [Fact]
    public void 声は_決めていなければ自分はいつもの声_参加者は参加者の声のまま()
    {
        var usual = VoiceSettings.Default;
        Assert.Equal(usual, OwnerPreview.Voice(OwnerSide.None, usual, others: false));
        Assert.Null(OwnerPreview.Voice(OwnerSide.None, usual, others: true));
        Assert.Equal(VoiceSettings.Standard, OwnerPreview.Voice(new OwnerSide("standard"), usual, others: true));
        Assert.Equal(VoiceSettings.Standard, OwnerPreview.YakuVoice(new OwnerSide(YakuVoice: "standard"), usual, others: false));
        Assert.Null(OwnerPreview.YakuVoice(OwnerSide.None, usual, others: true));
    }

    [Fact]
    public void オートはその画面のもの_実行していない変更は保存する形で比べる()
    {
        var usual = Mahjong.AI.AiLevel.Strongest;
        Assert.Equal((true, usual), OwnerPreview.Auto(OwnerSide.None, usual));
        Assert.Equal((true, Mahjong.AI.AiLevel.Random), OwnerPreview.Auto(new OwnerSide(Auto: OwnerAuto.Show, AutoLevel: Mahjong.AI.AiLevel.Random), usual));
        Assert.False(OwnerPreview.Auto(new OwnerSide(Auto: OwnerAuto.Hide), usual).Shown);
        var now = OwnerStyle.None with { Others = new OwnerSide(Stamps: ["rena_1"]) };
        Assert.False(OwnerPreview.HasChanges(null, now));
        Assert.False(OwnerPreview.HasChanges(now with { Others = new OwnerSide(Stamps: ["rena_1"]) }, now));   // 中身が同じなら変更なし
        Assert.True(OwnerPreview.HasChanges(now with { Mine = new OwnerSide(Stamps: ["rena_1"]) }, now));   // 自分の画面だけ変えても変更
        Assert.True(OwnerPreview.HasChanges(now with { Mine = new OwnerSide(Auto: OwnerAuto.Hide) }, now));
    }
}


/// <summary>管理者の合言葉の欄を開く、見えない入口(クレジットの見出し・ドラの枠のいちばん右の牌を、すばやく 7 回タップ)。</summary>
public class SecretTapsTests
{
    [Fact]
    public void すばやく7回タップしたときだけ開き_間が空いたら数え直す()
    {
        var taps = new SecretTaps();
        var t = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < 6; i++) Assert.False(taps.Tap(t.AddMilliseconds(i * 300)));
        Assert.False(taps.Tap(t.AddMilliseconds(5 * 300 + 1500)));   // 7 回目の前に 1.5 秒空いた: 1 回目からやり直し
        var restart = t.AddMilliseconds(5 * 300 + 1500);
        bool opened = false;
        for (int i = 1; i <= 6; i++) opened = taps.Tap(restart.AddMilliseconds(i * 300));
        Assert.True(opened);
        Assert.False(taps.Tap(restart.AddMilliseconds(7 * 300)));   // 開いたら 0 から数える
    }

    [Fact]
    public void 新しい対局で数えを捨てたら_はじめから7回タップし直す()
    {
        var taps = new SecretTaps();
        var t = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        for (int i = 0; i < 4; i++) taps.Tap(t.AddMilliseconds(i * 200));
        taps.Reset();
        bool opened = false;
        for (int i = 4; i < 10; i++) opened = taps.Tap(t.AddMilliseconds(i * 200));
        Assert.False(opened);   // 捨てたあとの 6 回では開かない
        Assert.True(taps.Tap(t.AddMilliseconds(10 * 200)));
    }
}
