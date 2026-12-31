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
        var client = new BattleClient(new MemoryStorage()) { WantedRoom = "1234" };   // 部屋 1234 に入った
        client.OnRoom(Room("1234", playing: true, version: 1));
        return client;
    }

    private static RoomState Room(string code, bool playing, long version) =>
        new(code, [new SeatInfo(0, "a", true, true)], new BattleSettings(), 0, playing) { Version = version };

    [Fact]
    public void 部屋の様子も古いものが後から届いたら使わない()
    {
        var client = InRoom();
        // 対局が終わった様子(3)のあとに、対局中の様子(2)が遅れて届いた。使うと「対局を始めています…」のままになる
        client.OnRoom(Room("1234", playing: false, version: 3));
        client.OnRoom(Room("1234", playing: true, version: 2));
        Assert.False(client.Room!.IsPlaying);
    }

    [Fact]
    public void 入ろうとしていない部屋の様子は使わない()
    {
        var client = new BattleClient(new MemoryStorage());
        client.OnRoom(Room("1234", playing: false, version: 5));   // 部屋を出たあとに遅れて届いた
        Assert.Null(client.Room);

        client.WantedRoom = "5678";
        client.OnRoom(Room("1234", playing: false, version: 6));   // 前にいた部屋のもの
        Assert.Null(client.Room);
        client.OnRoom(Room("5678", playing: false, version: 1));   // 入ろうとしている部屋のもの(入った返事より先に届くことがある)
        Assert.Equal("5678", client.Room!.Code);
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

    private static Mahjong.Engine.RoundResult Draw(params int[] deltas) =>
        new() { Type = Mahjong.Engine.RoundEndType.ExhaustiveDraw, ScoreDeltas = deltas, DealerContinues = false, TenpaiSeats = [0] };

    [Fact]
    public void 局の結果の画面が送り直されても_同じ結果なら同じインスタンスのまま_点数計算の演出を出し直さない()
    {
        var client = InRoom();
        client.OnSnapshot(new BattleSnapshot { Version = 1, IsRunning = true, RoundResult = Draw(3000, -1000, -1000, -1000), IsResultReady = true });
        var first = client.RoundResult;
        // ほかの人が「次へ」を押した・スタンプを出したなどで、同じ結果の画面が届き直す(SignalR から届くたびに別のインスタンス)
        client.OnSnapshot(new BattleSnapshot { Version = 2, IsRunning = true, RoundResult = Draw(3000, -1000, -1000, -1000), IsResultReady = true, WaitingForOthers = true });
        Assert.Same(first, client.RoundResult);
        Assert.True(client.WaitingForOthers);   // ほかのところは新しい画面のもの
        // 次の局の結果(中身が違う)は新しいもの
        client.OnSnapshot(new BattleSnapshot { Version = 3, IsRunning = true, RoundResult = Draw(-1000, 3000, -1000, -1000), IsResultReady = true });
        Assert.NotSame(first, client.RoundResult);
        Assert.Equal(3000, client.RoundResult!.ScoreDeltas[1]);

        var final = new Mahjong.Engine.GameResult([30000, 20000, 25000, 25000], [0, 2, 3, 1], 8);
        client.OnSnapshot(new BattleSnapshot { Version = 4, FinalResult = final });
        client.OnSnapshot(new BattleSnapshot { Version = 5, FinalResult = new Mahjong.Engine.GameResult([30000, 20000, 25000, 25000], [0, 2, 3, 1], 8) });
        Assert.Same(final, client.FinalResult);
    }

    private static PlayerView SomeView()
    {
        PublicPlayerInfo P(int seat) => new(seat, 35000, TileKind.East, [], [], false, 13);
        return new PlayerView(0, [], [], null, false, [P(0), P(1), P(2)], [], TileKind.East, TileKind.East, 1, 0, 0, 0, 30, RuleSet.Sanma);
    }

    [Fact]
    public void 終局の画面で次の対局が始まっても_最初の盤面が届くまで待機画面に戻らない()
    {
        var client = InRoom();
        client.OnSnapshot(new BattleSnapshot { Version = 1, IsRunning = true, View = SomeView() });
        var final = new Mahjong.Engine.GameResult([35000, 35000, 35000], [0, 1, 2], 3);
        client.OnSnapshot(new BattleSnapshot { Version = 2, IsRunning = false, View = SomeView(), FinalResult = final });
        int games = client.GameCount;

        // 部屋主が「続けて対局する」を押した直後: サーバーは盤面の無い画面を送ってくる
        client.OnSnapshot(new BattleSnapshot { Version = 3, IsRunning = true });
        Assert.True(client.HasGame);             // 対局画面(終局の画面)のまま。待機画面には戻らない
        Assert.True(client.NextGameStarting);    // 「次の対局を始めています」
        Assert.Same(final, client.FinalResult);

        // 最初の盤面が届いたら、新しい対局の画面に切り替わる
        client.OnSnapshot(new BattleSnapshot { Version = 4, IsRunning = true, View = SomeView() });
        Assert.True(client.HasGame);
        Assert.False(client.NextGameStarting);
        Assert.Null(client.FinalResult);
        Assert.Equal(games + 1, client.GameCount);
    }
}
