using Mahjong.AI;

namespace Mahjong.Online.Tests;

/// <summary>対局中のスタンプ(SeatStamp)を、部屋の全員に席を回して送る。続けて出しすぎたら断る。</summary>
public class SeatStampTests
{
    private static BattleRoom NewRoom(FakeSender sender, int cooldownMs = 60_000, int showMs = 60_000)
    {
        var room = new BattleRoom("1234", sender, new AgentFactory(), timing: new BattleTiming
        {
            CpuDelayMs = 1000, StartEffectMs = 0, ReadyTimeoutMs = 60_000, StampCooldownMs = cooldownMs, StampShowMs = showMs,
        });
        sender.Room = room;
        room.Join("a", "A");
        room.Join("b", "B");
        return room;
    }

    [Fact]
    public void 対局が始まる前と_知らない形のIDは断る()
    {
        var room = NewRoom(new FakeSender());
        try
        {
            Assert.False(room.SendStamp("a", "nice"));   // 待機画面ではまだ出せない
            Assert.True(room.Start("a", 5));
            Assert.False(room.SendStamp("a", "<script>"));
            Assert.False(room.SendStamp("a", ""));
            Assert.False(room.SendStamp("x", "nice"));   // 部屋にいない人
        }
        finally
        {
            room.Close();
        }
    }

    [Fact]
    public void 出した人の席に入り_受け取る人ごとに席を回して送る_続けては出せない()
    {
        var room = NewRoom(new FakeSender());
        try
        {
            Assert.True(room.Start("a", 5));
            Assert.True(room.SendStamp("a", "nice"));
            var forA = room.SnapshotFor("a")!.SeatStamps;
            var forB = room.SnapshotFor("b")!.SeatStamps;
            Assert.Equal("nice", forA[0]!.Id);
            Assert.Equal(forA[0], forB[3]);   // B から見ると A は席 3
            Assert.Null(forB[0]);

            Assert.False(room.SendStamp("a", "thanks"));   // 間を空けずに出すと断る
            Assert.True(room.SendStamp("b", "thanks"));    // ほかの人は出せる
            Assert.Equal("thanks", room.SnapshotFor("a")!.SeatStamps[1]!.Id);
            Assert.True(room.SnapshotFor("a")!.SeatStamps[1]!.Serial > forA[0]!.Serial);   // 出した順の番号
        }
        finally
        {
            room.Close();
        }
    }

    [Fact]
    public async Task 間を空ければまた出せ_表示の時間が過ぎたら消える()
    {
        var room = NewRoom(new FakeSender(), cooldownMs: 50, showMs: 50);
        try
        {
            Assert.True(room.Start("a", 5));
            Assert.True(room.SendStamp("a", "nice"));
            int first = room.SnapshotFor("a")!.SeatStamps[0]!.Serial;
            await Task.Delay(120);
            Assert.Null(room.SnapshotFor("a")!.SeatStamps[0]);
            Assert.True(room.SendStamp("a", "nice"));   // 同じスタンプでも出し直せ、番号が変わる
            Assert.NotEqual(first, room.SnapshotFor("a")!.SeatStamps[0]!.Serial);
        }
        finally
        {
            room.Close();
        }
    }
}
