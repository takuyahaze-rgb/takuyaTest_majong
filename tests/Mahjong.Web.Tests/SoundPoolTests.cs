using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>音の部品の使い回し(SoundPool)。鳴っている声を、次の音で途中で切らないこと。</summary>
public class SoundPoolTests
{
    [Fact]
    public void 空いている部品から使い鳴っている部品は使わない()
    {
        var pool = new SoundPool(3);
        var a = pool.Take();
        pool.Started(a.Index, a.Ticket);
        var b = pool.Take();
        pool.Started(b.Index, b.Ticket);
        Assert.NotEqual(a.Index, b.Index);

        // a が鳴り終わったら、a の部品がまた空く(c は空いている 3 つ目、d は a の部品)
        Assert.True(pool.Ended(a.Index));
        var c = pool.Take();
        var d = pool.Take();
        Assert.NotEqual(b.Index, c.Index);
        Assert.NotEqual(b.Index, d.Index);
        Assert.False(pool.IsFree(b.Index));   // b はまだ鳴っている
    }

    [Fact]
    public void 全部使っていたらいちばん前に鳴らした部品を使う()
    {
        var pool = new SoundPool(2);
        var a = pool.Take();
        var b = pool.Take();
        var c = pool.Take();
        Assert.Equal(a.Index, c.Index);
        var d = pool.Take();
        Assert.Equal(b.Index, d.Index);
    }

    [Fact]
    public void 前の音の鳴り終わりや失敗であとの音を空きにしない()
    {
        var pool = new SoundPool(1);
        var a = pool.Take();
        pool.Started(a.Index, a.Ticket);
        var b = pool.Take();                       // 全部使っているので a の部品を譲る
        Assert.False(pool.Ended(a.Index));          // a の鳴り終わりが、b を鳴らす前に届いた
        Assert.False(pool.Release(a.Index, a.Ticket));   // a は鳴らせなかった(b に譲ったため)
        Assert.True(pool.IsCurrent(b.Index, b.Ticket));
        Assert.False(pool.IsFree(b.Index));

        pool.Started(b.Index, b.Ticket);
        Assert.True(pool.Ended(b.Index));           // b が鳴り終わったら空く
        Assert.True(pool.IsFree(b.Index));
    }

    [Fact]
    public void 鳴らせなかった音と止めた音の部品は空きに戻る()
    {
        var pool = new SoundPool(2);
        var a = pool.Take();
        Assert.True(pool.Release(a.Index, a.Ticket));
        Assert.True(pool.IsFree(a.Index));
        Assert.False(pool.IsCurrent(a.Index, a.Ticket));   // 止めたあとは鳴らさない
        Assert.False(pool.Release(a.Index, a.Ticket));     // 2 回目は何もしない
        Assert.False(pool.Ended(a.Index));
    }

    [Fact]
    public void 音を鳴らすと番号を返し止めるときと鳴り終わりに使える()
    {
        var bus = new SoundBus();
        SoundRequest? got = null;
        long? stopped = null;
        bus.PlayRequested += r => got = r;
        bus.StopRequested += id => stopped = id;
        bool ended = false;
        long id1 = bus.Play("sounds/ron.wav", () => ended = true);
        long id2 = bus.Play("sounds/pon.wav");
        Assert.NotEqual(id1, id2);
        Assert.Equal("sounds/pon.wav", got!.Src);
        bus.Stop(id1);
        Assert.Equal(id1, stopped);
        Assert.False(ended);
    }

    [Fact]
    public void BGMは同じ曲なら知らせない()
    {
        var bus = new SoundBus();
        var changes = new List<string?>();
        bus.BgmChanged += changes.Add;
        bus.SetBgm("sounds/bgm/a.mp3");
        bus.SetBgm("sounds/bgm/a.mp3");
        bus.SetBgm(null);
        bus.SetBgm(null);
        Assert.Equal(["sounds/bgm/a.mp3", null], changes);
    }
}
