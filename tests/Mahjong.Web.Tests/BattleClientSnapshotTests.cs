using Mahjong.Core;
using Mahjong.Online;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>対戦でサーバーから届いた画面の受け取り方(BattleClient)のテスト。</summary>
public class BattleClientSnapshotTests
{
    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    private static readonly TurnOptions SomeTurn = new(null, null, [], [], [], [], false, false);

    private static BattleClient InRoom()
    {
        var client = new BattleClient(new MemoryStorage());
        client.OnRoom(new RoomState("1234", [new SeatInfo(0, "a", true, true)], new BattleSettings(), 0, true));
        return client;
    }

    [Fact]
    public void 後から作られた画面より遅れて届いた古い画面は使わない()
    {
        var client = InRoom();
        // サーバーでは「手番の入力待ちになる前の画面(9)」→「入力待ちの画面(10)」の順に作ったが、届く順が入れ替わった
        client.OnSnapshot(new BattleSnapshot { Version = 10, IsRunning = true, Turn = SomeTurn });
        client.OnSnapshot(new BattleSnapshot { Version = 9, IsRunning = true });
        Assert.NotNull(client.Turn);   // 入力待ちが消えない(消えると制限時間なしの対局はそのまま止まる)

        client.OnSnapshot(new BattleSnapshot { Version = 11, IsRunning = true });
        Assert.Null(client.Turn);   // 新しい画面は使う
    }

    [Fact]
    public void 番号の無い画面は古いサーバーのものとして毎回使う()
    {
        var client = InRoom();
        client.OnSnapshot(new BattleSnapshot { IsRunning = true, Turn = SomeTurn });
        client.OnSnapshot(new BattleSnapshot { IsRunning = true });
        Assert.Null(client.Turn);
    }

    [Fact]
    public void 待機画面に戻ったあとに遅れて届いた前の対局の画面は使わない()
    {
        var client = InRoom();
        client.OnSnapshot(new BattleSnapshot { Version = 50, IsRunning = true });
        client.BackToLobby();
        client.OnSnapshot(new BattleSnapshot { Version = 49, IsRunning = false, FinalResult = new Mahjong.Engine.GameResult([35000, 35000, 35000], [0, 1, 2], 3) });
        Assert.False(client.HasGame);
        Assert.Null(client.FinalResult);
        // 同じ部屋の次の対局の画面(番号は続き)は使う
        client.OnSnapshot(new BattleSnapshot { Version = 51, IsRunning = true, Turn = SomeTurn });
        Assert.NotNull(client.Turn);
    }
}
