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
        Assert.Null(style.ToggleStamp("rena_1").ToggleStamp("zundamon_2").Stamps);
        Assert.Null(OwnerStyle.None.ToggleStamp("hello").Stamps);   // 文字のスタンプ・知らない ID は入らない
    }

    [Fact]
    public void スタンプはURLで使えるものと_席のどれかが解放したものが使える()
    {
        SeatStyle?[] seats = [null, new SeatStyle(Stamps: ["zundamon_1"]), null, new SeatStyle("rena")];
        Assert.False(OwnerStyles.TextStampsOn(false, seats));
        Assert.True(OwnerStyles.TextStampsOn(true, seats));
        Assert.True(OwnerStyles.TextStampsOn(false, [null, new SeatStyle(TextStamps: true)]));
        Assert.Equal(new HashSet<string> { "rena_2", "zundamon_1" }, OwnerStyles.CharacterStampsOn(["rena_2"], seats));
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
