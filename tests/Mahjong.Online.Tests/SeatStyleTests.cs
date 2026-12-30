using Mahjong.AI;

namespace Mahjong.Online.Tests;

/// <summary>管理者が決める席の見た目と声(SeatStyle)を、部屋の全員に席を回して送る。</summary>
public class SeatStyleTests
{
    [Fact]
    public void IDに使えない文字や長すぎる値は捨て_何も残らなければnull()
    {
        Assert.Equal(new SeatStyle("rena", null, "zundamon"), new SeatStyle("rena", "<script>", "zundamon").Normalize());
        Assert.Null(new SeatStyle("", new string('a', 25), "Rena").Normalize());
        Assert.Null(new SeatStyle().Normalize());
    }

    [Fact]
    public void 解放するスタンプは使えない文字と重なりを捨て_多すぎたら切る()
    {
        Assert.Equal(new SeatStyle(Stamps: ["rena_1", "zundamon_2"]), new SeatStyle(Stamps: ["rena_1", "<x>", "rena_1", "zundamon_2"]).Normalize());
        Assert.Equal(new SeatStyle(TextStamps: true, Stamps: []), new SeatStyle(TextStamps: true, Stamps: ["BAD"]).Normalize());   // 使えない ID だけなら「1 つも使えない」
        Assert.Equal(new SeatStyle(Stamps: []), new SeatStyle(Stamps: []).Normalize());   // 空は「1 つも使えない」(いつもの null とは別)
        Assert.NotEqual(new SeatStyle(Stamps: []), new SeatStyle());
        Assert.Equal(new SeatStyle(TextStamps: false), new SeatStyle(TextStamps: false).Normalize());   // 使えなくする
        Assert.Null(new SeatStyle(VoiceForAll: true).Normalize());   // 「全員の声」は声を決めているときだけ
        Assert.Equal(new SeatStyle(Voice: "standard", VoiceForAll: true), new SeatStyle(Voice: "standard", VoiceForAll: true).Normalize());
        var many = Enumerable.Range(0, 100).Select(i => $"s{i}").ToArray();
        Assert.Equal(SeatStyle.MaxStamps, new SeatStyle(Stamps: many).Normalize()!.Stamps!.Count);
        Assert.NotEqual(new SeatStyle(Stamps: ["a", "b"]), new SeatStyle(Stamps: ["b", "a"]));
        Assert.Equal(new SeatStyle(Stamps: ["a"]).GetHashCode(), new SeatStyle(Stamps: ["a"]).GetHashCode());
    }

    [Fact]
    public async Task 決めた人の席に入り_受け取る人ごとに席を回して送る()
    {
        var sender = new FakeSender();
        var room = new BattleRoom("1234", sender, new AgentFactory(), timing: new BattleTiming { CpuDelayMs = 1000, StartEffectMs = 0, ReadyTimeoutMs = 60_000 });
        sender.Room = room;
        room.Join("a", "A");
        room.Join("b", "B");
        room.SetStyle("a", new SeatStyle("rena", "standard"));
        Assert.True(room.Start("a", 5));
        try
        {
            var forB = room.SnapshotFor("b")!;
            Assert.Equal([null, null, null, new SeatStyle("rena", "standard")], forB.SeatStyles);   // B から見ると A は席 3
            Assert.Equal(new SeatStyle("rena", "standard"), room.SnapshotFor("a")!.SeatStyles[0]);

            room.SetStyle("a", null);   // 取り消すと消える
            Assert.All(room.SnapshotFor("b")!.SeatStyles, s => Assert.Null(s));
        }
        finally
        {
            room.Close();
        }
        await Task.CompletedTask;
    }
}
