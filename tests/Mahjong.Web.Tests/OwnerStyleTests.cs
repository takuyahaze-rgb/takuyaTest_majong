using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>対戦の管理者が決める、自分の席のアイコンと声。</summary>
public class OwnerStyleTests
{
    [Fact]
    public void 端末に保存した形から読み戻せる_壊れた値は捨てる()
    {
        var style = new OwnerStyle("rena", "standard", "zundamon", Share: true);
        Assert.Equal(style, OwnerStyle.Parse(style.Format()));
        Assert.Equal(OwnerStyle.None, OwnerStyle.Parse(null));
        Assert.Equal(new OwnerStyle("miu"), OwnerStyle.Parse("h=miu;v=<bad>;s=0;x"));
    }

    [Fact]
    public void 自分だけなら相手には送らず_何も選んでいなければ送らない()
    {
        Assert.Null(new OwnerStyle("rena", Share: false).Shared);
        Assert.Equal(new SeatStyle("rena"), new OwnerStyle("rena", Share: true).Shared);
        Assert.Null(new OwnerStyle(Share: true).Shared);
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

/// <summary>管理者の合言葉の欄を開く、見えない入口(見出しをすばやく 7 回タップ)。</summary>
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
