using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者が決める、自分の席のアイコン・声・スタンプの解放と、項目ごとの「みんなにも」。</summary>
public class OwnerStyleTests
{
    [Fact]
    public void 端末に保存した形から読み戻せる_壊れた値は捨てる()
    {
        var style = new OwnerStyle("rena", "standard", "zundamon", true, ["zundamon_2", "rena_1"], OwnerShare.Icon | OwnerShare.Stamps);
        Assert.Equal(style, OwnerStyle.Parse(style.Format()));
        Assert.Equal(new OwnerStyle("zundamon"), OwnerStyle.Parse(new OwnerStyle("zundamon").Format()));
        Assert.Equal(new OwnerStyle(Stamps: ["rena_1"]), OwnerStyle.Parse("c=rena_1,nobody,hello"));   // 知らない ID・文字のスタンプは捨てる
        Assert.Equal(OwnerStyle.None, OwnerStyle.Parse(null));
        Assert.Equal(new OwnerStyle("miu"), OwnerStyle.Parse("h=miu;v=<bad>;s=0;x"));
    }

    [Fact]
    public void 前の形のs1はアイコンと声をまとめてみんなにも()
    {
        var old = OwnerStyle.Parse("h=rena;v=standard;y=;s=1");
        Assert.Equal(new OwnerStyle("rena", "standard", Share: OwnerShare.Icon | OwnerShare.Voice | OwnerShare.YakuVoice), old);
        Assert.Equal(OwnerShare.None, OwnerStyle.Parse("h=rena;s=0").Share);
    }

    [Fact]
    public void 相手に送るのはみんなにもにした項目だけ_何も無ければ送らない()
    {
        var style = new OwnerStyle("rena", "standard", "zundamon", true, ["rena_1"]);
        Assert.Null(style.Shared);   // 自分だけ
        Assert.Equal(new SeatStyle("rena"), style.WithShare(OwnerShare.Icon, true).Shared);
        Assert.Equal(new SeatStyle(Voice: "standard", TextStamps: true),
            style.WithShare(OwnerShare.Voice, true).WithShare(OwnerShare.TextStamps, true).Shared);
        Assert.Equal(new SeatStyle(YakuVoice: "zundamon", Stamps: ["rena_1"]),
            style.WithShare(OwnerShare.YakuVoice, true).WithShare(OwnerShare.Stamps, true).Shared);
        Assert.Null(style.WithShare(OwnerShare.Icon, true).WithShare(OwnerShare.Icon, false).Shared);
        Assert.Null(new OwnerStyle(Share: OwnerShare.Icon | OwnerShare.TextStamps).Shared);   // 選んでいない項目は「みんなにも」でも送らない
        Assert.Equal(new SeatStyle("rena", "standard", "zundamon", true, ["rena_1"]), style.Style);
    }

    [Fact]
    public void キャラクタースタンプの解放は押すごとに切り替わり_並びはスタンプの順()
    {
        var style = OwnerStyle.None.ToggleStamp("zundamon_2").ToggleStamp("rena_1");
        Assert.Equal(["zundamon_2", "rena_1"], style.Stamps);
        Assert.True(style.Unlocks("rena_1"));
        Assert.Equal([], style.ToggleStamp("rena_1").ToggleStamp("zundamon_2").Stamps!);   // 全部外すと「1 つも使えない」
        Assert.Equal([], OwnerStyle.None.ToggleStamp("hello").Stamps!);   // 文字のスタンプ・知らない ID は入らない
        // いつもの(Stamps が null)からは、URL の設定で使えるものから切り替える
        string[] usual = ["zundamon_1", "zundamon_2"];
        Assert.True(OwnerStyle.None.Unlocks("zundamon_1", usual));
        Assert.Equal(["zundamon_2"], OwnerStyle.None.ToggleStamp("zundamon_1", usual).Stamps);
    }

    [Fact]
    public void スタンプは管理者が決めたものが_URLの設定の代わりになる()
    {
        // 誰も決めていなければ URL の設定のまま
        SeatStyle?[] none = [null, new SeatStyle("rena"), null, null];
        Assert.False(OwnerStyles.TextStampsOn(false, none));
        Assert.True(OwnerStyles.TextStampsOn(true, none));
        Assert.Equal(new HashSet<string> { "zundamon_1", "zundamon_2" }, OwnerStyles.CharacterStampsOn(["zundamon_1", "zundamon_2"], none));
        // 管理者が「しない」・使うスタンプを決めたら、URL で使えても、そのとおりにする
        SeatStyle?[] off = [null, new SeatStyle(TextStamps: false, Stamps: []), null, null];
        Assert.False(OwnerStyles.TextStampsOn(true, off));
        Assert.Empty(OwnerStyles.CharacterStampsOn(["zundamon_1", "zundamon_2"], off));
        Assert.True(OwnerStyles.TextStampsOn(false, [null, new SeatStyle(TextStamps: true)]));
        Assert.Equal(new HashSet<string> { "rena_1" }, OwnerStyles.CharacterStampsOn(["zundamon_1"], [null, new SeatStyle(Stamps: ["rena_1"])]));
        // 自分の席(席 0)の設定が先
        Assert.False(OwnerStyles.TextStampsOn(true, [new SeatStyle(TextStamps: false), new SeatStyle(TextStamps: true)]));
    }

    [Fact]
    public void 掛け声と役の声は_自分だけ_みんなにも_全員の声から選べる()
    {
        var style = new OwnerStyle(Voice: "standard", YakuVoice: "zundamon");
        Assert.Equal(VoiceShare.Mine, style.VoiceShareOf(OwnerShare.Voice));
        Assert.Null(style.Shared);
        var shared = style.WithVoiceShare(OwnerShare.Voice, VoiceShare.Shared);
        Assert.Equal(VoiceShare.Shared, shared.VoiceShareOf(OwnerShare.Voice));
        Assert.Equal(new SeatStyle(Voice: "standard"), shared.Shared);
        var all = style.WithVoiceShare(OwnerShare.Voice, VoiceShare.All).WithVoiceShare(OwnerShare.YakuVoice, VoiceShare.All);
        Assert.Equal(VoiceShare.All, all.VoiceShareOf(OwnerShare.YakuVoice));
        Assert.Equal(new SeatStyle(Voice: "standard", YakuVoice: "zundamon", VoiceForAll: true, YakuVoiceForAll: true), all.Shared);
        Assert.Equal(VoiceShare.Mine, all.WithVoiceShare(OwnerShare.Voice, VoiceShare.Mine).VoiceShareOf(OwnerShare.Voice));
        Assert.Equal(all, OwnerStyle.Parse(all.Format()));   // 保存して読み戻せる

        // 「全員の声」にした席があれば、声を決めていない席(CPU も)もその声。席が決めた声が先
        var usual = VoiceSettings.Default;
        SeatStyle?[] seats = [null, null, null, all.Shared];
        Assert.Equal(VoiceSettings.Standard, OwnerStyles.VoiceOf(null, seats, usual));
        Assert.Equal(usual, OwnerStyles.VoiceOf(null, [null, shared.Shared], usual));   // 「みんなにも」はその席だけ
        Assert.Equal(VoiceSettings.Standard, OwnerStyles.VoiceOf(shared.Shared, [null, shared.Shared], usual));

        // 通常・ヒロインモード(「全員の声」のボタンが無い)では、対戦で選んだ「全員の声」は使わず、CPU の声は変えない
        Assert.Equal(new SeatStyle(Voice: "standard", YakuVoice: "zundamon"), all.LocalStyle);
        Assert.Equal(usual, OwnerStyles.VoiceOf(null, [all.LocalStyle, null, null, null], usual));
        Assert.Null(OwnerStyle.None.LocalStyle);
    }

    [Fact]
    public void スタンプの解放は_いつもの_解放する_しないを保存できる_前の形も読める()
    {
        foreach (var s in new[] { new OwnerStyle(TextStamps: true), new OwnerStyle(TextStamps: false), new OwnerStyle(Stamps: []), new OwnerStyle(Stamps: ["rena_2"]) })
            Assert.Equal(s, OwnerStyle.Parse(s.Format()));
        // 前の形: t=0 と空の c= は「いつもの」(前は解放を足すだけだったので、今までの動きを変えない)
        Assert.Equal(OwnerStyle.None, OwnerStyle.Parse("h=;v=;y=;t=0;c=;s="));
        Assert.Equal(new OwnerStyle(TextStamps: true), OwnerStyle.Parse("t=1"));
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
    public void 自分の席は管理者なら自分の設定_ほかの席は届いたもの()
    {
        var own = new OwnerStyle("rena", "standard");   // 自分だけ
        SeatStyle?[] shared = [null, new SeatStyle("miu"), null, null];
        Assert.Equal(new SeatStyle("rena", "standard"), OwnerStyles.Of(0, shared, isOwner: true, own));
        Assert.Null(OwnerStyles.Of(0, shared, isOwner: false, own));   // 合言葉が合わなければ使わない
        Assert.Equal(new SeatStyle("miu"), OwnerStyles.Of(1, shared, isOwner: false, own));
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
}
