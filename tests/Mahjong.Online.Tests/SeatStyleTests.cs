using Mahjong.AI;

namespace Mahjong.Online.Tests;

/// <summary>管理者が決める席の声と、ほかの人が使えるもの(SeatStyle)・誰でも選べるアイコンを、部屋の全員に席を回して送る。</summary>
public class SeatStyleTests
{
    [Fact]
    public void IDに使えない文字や長すぎる値は捨て_何も残らなければnull()
    {
        Assert.Equal(new SeatStyle(null, "zundamon"), new SeatStyle("<script>", "zundamon").Normalize());
        Assert.Null(new SeatStyle(new string('a', 25), "Rena").Normalize());
        Assert.Null(new SeatStyle().Normalize());
    }

    [Fact]
    public void スタンプとアイコンは使えない文字と重なりを捨て_多すぎたら切る()
    {
        Assert.Equal(new SeatStyle(Stamps: ["rena_1", "zundamon_2"]), new SeatStyle(Stamps: ["rena_1", "<x>", "rena_1", "zundamon_2"]).Normalize());
        Assert.Equal(new SeatStyle(TextStamps: true, Stamps: []), new SeatStyle(TextStamps: true, Stamps: ["BAD"]).Normalize());   // 使えない ID だけなら「1 つも使えない」
        Assert.Equal(new SeatStyle(Stamps: []), new SeatStyle(Stamps: []).Normalize());   // 空は「1 つも使えない」(初期設定 null とは別)
        Assert.NotEqual(new SeatStyle(Stamps: []), new SeatStyle());
        Assert.Equal(new SeatStyle(TextStamps: false), new SeatStyle(TextStamps: false).Normalize());   // ほかの人は使えない
        Assert.Equal(new SeatStyle(Icons: ["rena"]), new SeatStyle(Icons: ["rena", "rena", "X"]).Normalize());
        Assert.Equal(new SeatStyle(Icons: []), new SeatStyle(Icons: []).Normalize());
        Assert.NotEqual(new SeatStyle(Icons: []), new SeatStyle(Stamps: []));
        var many = Enumerable.Range(0, 100).Select(i => $"s{i}").ToArray();
        Assert.Equal(SeatStyle.MaxStamps, new SeatStyle(Stamps: many).Normalize()!.Stamps!.Count);
        Assert.NotEqual(new SeatStyle(Stamps: ["a", "b"]), new SeatStyle(Stamps: ["b", "a"]));
        Assert.Equal(new SeatStyle(Stamps: ["a"], Icons: ["b"]).GetHashCode(), new SeatStyle(Stamps: ["a"], Icons: ["b"]).GetHashCode());
        // オート: 強さは出すときだけ・Lv1〜5 だけ持つ
        Assert.Equal(new SeatStyle(Auto: false), new SeatStyle(Auto: false, AutoLevel: 3).Normalize());
        Assert.Equal(new SeatStyle(Auto: true), new SeatStyle(Auto: true, AutoLevel: 9).Normalize());
        Assert.Equal(new SeatStyle(Auto: true, AutoLevel: 3), new SeatStyle(Auto: true, AutoLevel: 3).Normalize());
        Assert.NotEqual(new SeatStyle(Auto: true, AutoLevel: 3), new SeatStyle(Auto: true, AutoLevel: 4));
    }

    private static BattleRoom NewRoom(FakeSender sender)
    {
        var room = new BattleRoom("1234", sender, new AgentFactory(), timing: new BattleTiming { CpuDelayMs = 1000, StartEffectMs = 0, ReadyTimeoutMs = 60_000 });
        sender.Room = room;
        return room;
    }

    [Fact]
    public async Task 決めた人の席に入り_受け取る人ごとに席を回して送る()
    {
        var sender = new FakeSender();
        var room = NewRoom(sender);
        room.Join("a", "A");
        room.Join("b", "B");
        room.SetStyle("a", new SeatStyle("standard"));
        Assert.True(room.Start("a", 5));
        try
        {
            var forB = room.SnapshotFor("b")!;
            Assert.Equal([null, null, null, new SeatStyle("standard")], forB.SeatStyles);   // B から見ると A は席 3
            Assert.Equal(new SeatStyle("standard"), room.SnapshotFor("a")!.SeatStyles[0]);

            room.SetStyle("a", null);   // 取り消すと消える
            Assert.All(room.SnapshotFor("b")!.SeatStyles, s => Assert.Null(s));
        }
        finally
        {
            room.Close();
        }
        await Task.CompletedTask;
    }

    [Fact]
    public async Task アイコンは誰でも選べ_管理者が選べるアイコンを決めたら_それ以外はみんなの画面に出さない()
    {
        var sender = new FakeSender();
        var room = NewRoom(sender);
        room.Join("a", "A");
        room.Join("b", "B");
        room.SetIcon("a", "zundamon");
        room.SetIcon("b", "rena");
        room.SetIcon("b", "<bad>");   // 使えない ID は無視する
        Assert.True(room.Start("a", 5));
        try
        {
            Assert.Equal(["rena", null, null, "zundamon"], room.SnapshotFor("b")!.SeatIcons);   // B から見ると A は席 3
            Assert.Equal(["zundamon", "rena", null, null], room.SnapshotFor("a")!.SeatIcons);

            // 管理者 A が「みんなにも」で ずんだもん だけ選べるようにすると、B の rena は出さない(A 自身のアイコンは出す)
            room.SetStyle("a", new SeatStyle(Icons: ["zundamon"]));
            Assert.Equal(["zundamon", null, null, null], room.SnapshotFor("a")!.SeatIcons);
            room.SetIcon("b", "zundamon");
            Assert.Equal(["zundamon", null, null, "zundamon"], room.SnapshotFor("b")!.SeatIcons);

            // 「自分のみ」(ほかの人は 1 つも選べない)なら、A のアイコンだけ出す
            room.SetStyle("a", new SeatStyle(Icons: []));
            Assert.Equal(["zundamon", null, null, null], room.SnapshotFor("a")!.SeatIcons);

            room.SetStyle("a", null);   // 初期設定に戻すと、また出る
            room.SetIcon("a", null);
            Assert.Equal([null, "zundamon", null, null], room.SnapshotFor("a")!.SeatIcons);
        }
        finally
        {
            room.Close();
        }
        await Task.CompletedTask;
    }
}
