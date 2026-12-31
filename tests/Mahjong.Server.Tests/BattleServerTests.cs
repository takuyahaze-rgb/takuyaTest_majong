using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Online;
using Mahjong.Web.Game;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Mahjong.Server.Tests;

/// <summary>
/// 本物の SignalR でサーバー(Mahjong.Server)とブラウザ側(BattleClient)をつなぎ、
/// 部屋を作る → 入る → 設定を変える → 対局する → 終局する、までが通るかを確かめる。
/// 受け渡すデータ(牌・合法手・結果)が SignalR の JSON で正しく行き来することもここで確かめる。
/// </summary>
public class BattleServerTests : IClassFixture<BattleServerTests.Server>
{
    public sealed class Server : WebApplicationFactory<Program>
    {
        public const string OwnerKeyForTest = "テスト用の合言葉";

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.ConfigureServices(services =>
            {
                services.AddSingleton(new BattleTiming
                {
                    CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000,
                });
                services.AddSingleton(new OwnerKey(OwnerKeyForTest));   // 管理者の合言葉(本番は Render の環境変数)
            });
    }

    private sealed class MemoryStorage : IKeyValueStorage
    {
        private readonly Dictionary<string, string> _values = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(_values.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { _values[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { _values.Remove(key); return Task.CompletedTask; }
    }

    private readonly Server _server;

    public BattleServerTests(Server server) => _server = server;

    private async Task<BattleClient> ConnectAsync(string name, IKeyValueStorage? storage = null)
    {
        var client = new BattleClient(storage ?? new MemoryStorage())
        {
            // テスト用サーバーには、メモリの中の HTTP でつなぐ
            ConfigureHttp = o =>
            {
                o.HttpMessageHandlerFactory = _ => _server.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
            },
            RetryDelay = TimeSpan.FromMilliseconds(100),
        };
        await client.LoadAsync();
        client.Name = name;
        Assert.True(await client.ConnectAsync(_server.Server.BaseAddress.ToString()));
        return client;
    }

    /// <summary>ブラウザの代わりに自動で打つ(ツモ切り・パス・次へ)。</summary>
    private static void AutoPlay(BattleClient c)
    {
        var gate = new object();
        c.Changed += () =>
        {
            lock (gate)
            {
                if (c.Turn is { } t)
                    c.Submit(TurnAction.Discard(t.DrawnTile is Tile d && t.Discards.Any(x => x.Id == d.Id) ? d : t.Discards[^1]));
                else if (c.Call is not null) c.Submit(CallDecision.Pass);
                else if (c.RoundResult is not null && c.IsResultReady && !c.WaitingForOthers) c.NextRound();
            }
        };
    }

    private static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 120_000)
    {
        var until = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < until, "時間内に終わりませんでした");
            await Task.Delay(20);
        }
    }

    [Fact]
    public async Task 二人とCPUで最後まで対局できる()
    {
        var a = await ConnectAsync("A");
        var b = await ConnectAsync("B");

        Assert.True(await a.CreateRoomAsync());
        string code = a.Room!.Code;
        Assert.Matches("^[0-9]{4}$", code);
        Assert.True(await b.JoinAsync(code));
        await WaitUntilAsync(() => a.Room?.HumanCount == 2, 10_000);
        Assert.True(a.Room!.IsHost);
        Assert.False(b.Room!.IsHost);
        Assert.Equal(1, b.Room.YourSeat);

        // 部屋主だけが設定を変えられる
        await b.UpdateSettingsAsync(b.Room.Settings with { TimeLimitSeconds = 30 });
        await a.UpdateSettingsAsync((a.Room.Settings with { TimeLimitSeconds = 10 }).WithCpuLevel(3, AiLevel.Strongest));
        await WaitUntilAsync(() => b.Room?.Settings.TimeLimitSeconds == 10, 10_000);
        Assert.Equal(AiLevel.Strongest, b.Room!.Settings.CpuLevelOf(3));   // CPU ごとの強さもサーバー越しに届く
        Assert.False(await b.StartGameAsync());

        AutoPlay(a);
        AutoPlay(b);
        Assert.True(await a.StartGameAsync(seed: 5));

        await WaitUntilAsync(() => a.FinalResult is not null && !a.IsRunning && b.FinalResult is not null && !b.IsRunning);
        Assert.Null(a.Error);
        Assert.Equal(100_000, a.FinalResult!.FinalScores.Sum());
        // それぞれ自分が席 0 になるよう回してある
        Assert.Equal(["A", "B", "CPU1", "CPU2"], a.SeatNames);
        Assert.Equal(5, a.Seed);   // 管理者が決めたシードで対局する
        Assert.Equal(["B", "CPU1", "CPU2", "A"], b.SeatNames);
        Assert.Equal(a.FinalResult.FinalScores[0], b.FinalResult!.FinalScores[3]);
        Assert.Equal(10, a.TimeLimitSeconds);
        Assert.False(a.Room!.IsPlaying);

        // 終局のあとは待機画面に戻れる
        a.BackToLobby();
        Assert.False(a.HasGame);
        Assert.NotNull(a.Room);

        await a.LeaveRoomAsync();
        await WaitUntilAsync(() => b.Room is { IsHost: true }, 10_000);   // 部屋主が出たら次の人に移る
    }

    [Fact]
    public async Task 合言葉が合う人だけが管理者になり_みんなにもを選ぶと相手の画面にも声とスタンプの設定が届く()
    {
        var ownerStorage = new MemoryStorage();
        await ownerStorage.SetAsync(BattleClient.OwnerKeyName, Server.OwnerKeyForTest);
        var guestStorage = new MemoryStorage();
        await guestStorage.SetAsync(BattleClient.OwnerKeyName, "ちがう合言葉");
        var a = await ConnectAsync("A", ownerStorage);
        var b = await ConnectAsync("B", guestStorage);

        Assert.True(await a.CreateRoomAsync());
        Assert.True(await b.JoinAsync(a.Room!.Code));
        Assert.True(a.IsOwner);
        Assert.False(b.IsOwner);   // 合言葉が違えば管理者にならない
        Assert.False(await b.SaveOwnerKeyAsync("まちがい"));   // 入れ直しても違えば保存しない(前のものはそのまま)
        Assert.Equal("ちがう合言葉", await guestStorage.GetAsync(BattleClient.OwnerKeyName));
        Assert.True(await a.SaveOwnerKeyAsync(Server.OwnerKeyForTest));

        await a.SetOwnerStyleAsync(new OwnerStyle(new OwnerSide("metan", Stamps: ["rena_1"]), new OwnerSide("standard", Stamps: ["zundamon_1"])));
        await b.SetOwnerStyleAsync(new OwnerStyle(OwnerSide.None, new OwnerSide("standard", Stamps: [])));   // 管理者でない人は送っても届かない
        await a.SetPlayerIconAsync("rena");   // アイコンは誰でも選べる
        await b.SetPlayerIconAsync("miu");
        AutoPlay(a);
        AutoPlay(b);
        Assert.True(await a.StartGameAsync(seed: 5));

        // B の画面では A は席 3(左)。A の決めた声とスタンプの設定が届き(参加者の画面の分だけ。自分の画面の分は届かない)、B の席には何も無い
        await WaitUntilAsync(() => b.SeatStyles.Count == 4 && b.SeatStyles[3] is not null, 20_000);
        Assert.Equal(new SeatStyle("standard", Stamps: ["zundamon_1"]), b.SeatStyles[3]);   // 選んだキャラクタースタンプも届く
        // アイコンは送った人の席に届く(画面が描き直すたびに送るので、ここでは手で送る)
        await a.SyncIconAsync("rena");
        await b.SyncIconAsync("miu");
        await WaitUntilAsync(() => b.SeatIcons.Count == 4 && b.SeatIcons[3] == "rena" && a.SeatIcons.Count == 4 && a.SeatIcons[1] == "miu", 20_000);
        Assert.Null(b.SeatStyles[0]);
        Assert.Null(a.SeatStyles[1]);

        // 初期設定に戻すと、相手の画面からは消える
        await a.SetOwnerStyleAsync(a.OwnerStyle with { Others = OwnerSide.None });
        await WaitUntilAsync(() => b.SeatStyles.Count == 4 && b.SeatStyles[3] is null, 20_000);

        await a.LeaveRoomAsync();
        await b.LeaveRoomAsync();
    }

    [Fact]
    public async Task 対局中に一回だけ入れた合言葉は保存せず_終わったら管理者でなくなり相手の画面からも消える()
    {
        var storage = new MemoryStorage();
        var a = await ConnectAsync("A", storage);
        var b = await ConnectAsync("B", new MemoryStorage());
        Assert.True(await a.CreateRoomAsync());
        Assert.True(await b.JoinAsync(a.Room!.Code));
        Assert.False(a.IsOwner);
        await a.SetOwnerStyleAsync(new OwnerStyle(new OwnerSide("zundamon"), new OwnerSide("zundamon")));

        Assert.False(await a.TryOwnerKeyOnceAsync("まちがい", battle: true, ""));
        Assert.True(await a.TryOwnerKeyOnceAsync(Server.OwnerKeyForTest, battle: true, ""));
        Assert.True(a.IsOwner);
        Assert.True(a.HasSessionKey);
        Assert.Null(await storage.GetAsync(BattleClient.OwnerKeyName));   // 端末には保存しない
        await WaitUntilAsync(() => b.Room is not null, 5_000);
        AutoPlay(a);
        AutoPlay(b);
        Assert.True(await a.StartGameAsync(seed: 5));
        await WaitUntilAsync(() => b.SeatStyles.Count == 4 && b.SeatStyles[3] is not null, 20_000);
        Assert.Equal(new SeatStyle("zundamon"), b.SeatStyles[3]);

        await a.EndOwnerSessionAsync();   // 終局した
        Assert.False(a.IsOwner);
        Assert.False(a.HasSessionKey);
        await WaitUntilAsync(() => b.SeatStyles.Count == 4 && b.SeatStyles[3] is null, 20_000);

        await a.LeaveRoomAsync();
        await b.LeaveRoomAsync();
    }

    [Fact]
    public async Task 通常モードの対局中に入れた合言葉は_確かめるだけのURLで確かめる()
    {
        var storage = new MemoryStorage();
        var client = new BattleClient(storage) { CreateHttp = () => _server.CreateClient() };
        string url = _server.Server.BaseAddress.ToString();
        Assert.False(await client.TryOwnerKeyOnceAsync("まちがい", battle: false, url));
        Assert.False(client.IsLocalOwner);
        Assert.True(await client.TryOwnerKeyOnceAsync(" " + Server.OwnerKeyForTest + " ", battle: false, url));
        Assert.True(client.IsLocalOwner);
        Assert.False(client.IsOwner);   // 対戦の部屋の管理者になるわけではない
        Assert.Null(await storage.GetAsync(BattleClient.OwnerKeyName));
        await client.EndOwnerSessionAsync();
        Assert.False(client.IsLocalOwner);
        client.CreateHttp = null;
        Assert.Null(await client.TryOwnerKeyOnceAsync(Server.OwnerKeyForTest, battle: false, "http://localhost:1"));   // つながらなければ確かめられない
    }

    [Fact]
    public async Task クレジットで入れた合言葉は_つながっていなくても確かめるだけのURLで確かめて保存する()
    {
        var storage = new MemoryStorage();
        var client = new BattleClient(storage) { CreateHttp = () => _server.CreateClient() };
        string url = _server.Server.BaseAddress.ToString();
        Assert.False(await client.SaveOwnerKeyAsync("まちがい", url));
        Assert.Null(await storage.GetAsync(BattleClient.OwnerKeyName));   // 違う合言葉は保存しない
        Assert.False(await client.VerifySavedOwnerKeyAsync(url));          // 保存していなければ false
        Assert.True(await client.SaveOwnerKeyAsync(Server.OwnerKeyForTest, url));
        Assert.Equal(Server.OwnerKeyForTest, await storage.GetAsync(BattleClient.OwnerKeyName));
        Assert.False(client.IsOwner);   // 部屋の管理者になるのは、部屋に入って確かめたとき
        Assert.True(client.IsLocalOwner);   // 通常・ヒロインモードでは、すぐ管理者になる
        await client.EndOwnerSessionAsync();   // 終局しても、保存した合言葉の分はそのまま
        Assert.True(client.IsLocalOwner);
        Assert.True(await client.VerifySavedOwnerKeyAsync(url));

        // 開き直した端末(合言葉は保存してある): モードの画面を開いたときに確かめて管理者になる
        var reopened = new BattleClient(storage) { CreateHttp = () => _server.CreateClient() };
        Assert.False(reopened.IsLocalOwner);
        await reopened.CheckSavedOwnerAsync(url);
        Assert.True(reopened.IsLocalOwner);
        Assert.False(await reopened.SaveOwnerKeyAsync(null));   // 消すと管理者でなくなる
        Assert.False(reopened.IsLocalOwner);
        await reopened.CheckSavedOwnerAsync(url);
        Assert.False(reopened.IsLocalOwner);
        Assert.True(await client.SaveOwnerKeyAsync(Server.OwnerKeyForTest, url));
        client.CreateHttp = null;
        Assert.Null(await client.VerifySavedOwnerKeyAsync("http://localhost:1"));   // つながらなければ確かめられない
        Assert.Null(await client.SaveOwnerKeyAsync("べつの合言葉"));                 // URL が無ければ、保存だけして確かめない
        Assert.Equal("べつの合言葉", await storage.GetAsync(BattleClient.OwnerKeyName));
    }

    [Fact]
    public async Task 対局中に出したスタンプが相手の画面の自分の席に届き_続けては出せない()
    {
        var a = await ConnectAsync("A", new MemoryStorage());
        var b = await ConnectAsync("B", new MemoryStorage());
        Assert.True(await a.CreateRoomAsync());
        Assert.True(await b.JoinAsync(a.Room!.Code));
        Assert.False(await a.SendStampAsync("nice"));   // 待機画面では出せない
        AutoPlay(a);
        AutoPlay(b);
        Assert.True(await a.StartGameAsync(seed: 5));
        await WaitUntilAsync(() => a.HasGame, 20_000);

        Assert.True(await a.SendStampAsync("nice"));
        await WaitUntilAsync(() => b.SeatStamps.Count == 4 && b.SeatStamps[3] is not null, 20_000);   // B の画面では A は席 3(左)
        Assert.Equal("nice", b.SeatStamps[3]!.Id);
        Assert.False(await a.SendStampAsync("thanks"));   // 続けては出せない

        await a.LeaveRoomAsync();
        await b.LeaveRoomAsync();
    }

    [Fact]
    public async Task 対局が止まっている間に読み込み直しても対局画面に戻れる()
    {
        var a = await ConnectAsync("A");
        var storage = new MemoryStorage();
        var b = await ConnectAsync("B", storage);
        Assert.True(await a.CreateRoomAsync());
        string code = a.Room!.Code;
        Assert.True(await b.JoinAsync(code));
        await a.UpdateSettingsAsync(a.Room.Settings with { TimeLimitSeconds = 0 });
        await WaitUntilAsync(() => b.Room?.Settings.TimeLimitSeconds == 0, 10_000);
        Assert.True(await a.StartGameAsync(seed: 5));
        // 誰も打たないので、親(A)の手番で止まったまま。画面はもう届かない
        await WaitUntilAsync(() => a.Turn is not null && b.HasGame, 10_000);

        // B が読み込み直す(同じ端末なので同じ ID で入り直す)
        await b.DisposeAsync();
        var b2 = await ConnectAsync("B", storage);
        Assert.True(await b2.JoinAsync(code));
        await WaitUntilAsync(() => b2.HasGame, 5_000);   // 入ったときに届く画面で、すぐ対局画面に戻る
        Assert.True(b2.IsRunning);
    }

    [Fact]
    public async Task 接続が切れたあと_もう一度つなぐと同じ席に戻る()
    {
        var a = await ConnectAsync("A");
        var b = await ConnectAsync("B");
        Assert.True(await a.CreateRoomAsync());
        Assert.True(await b.JoinAsync(a.Room!.Code));
        await a.UpdateSettingsAsync(a.Room.Settings with { TimeLimitSeconds = 0 });
        await WaitUntilAsync(() => b.Room?.Settings.TimeLimitSeconds == 0, 10_000);
        Assert.True(await a.StartGameAsync(seed: 5));
        await WaitUntilAsync(() => a.Turn is not null && b.HasGame, 10_000);

        // 自動のつなぎ直しもあきらめるほど長く切れた(スマホを閉じていた など)
        // (接続を止めると、自動ではつなぎ直さず、つなぎ直しをあきらめたときと同じく Failed になる)
        var hub = (Microsoft.AspNetCore.SignalR.Client.HubConnection)typeof(BattleClient)
            .GetField("_hub", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(b)!;
        await hub.StopAsync();
        await WaitUntilAsync(() => b.Connection == BattleConnection.Failed, 10_000);
        await WaitUntilAsync(() => a.Room!.Seats[1].IsConnected == false, 10_000);   // サーバーも切れたと分かった

        Assert.True(await b.ReconnectAsync(_server.Server.BaseAddress.ToString()));
        Assert.Equal(BattleConnection.Connected, b.Connection);
        await WaitUntilAsync(() => a.Room!.Seats[1].IsConnected, 10_000);   // 同じ席(席 1)に戻った
        Assert.Equal(1, b.Room!.YourSeat);
        await WaitUntilAsync(() => b.HasGame && b.IsRunning, 5_000);
    }

    [Fact]
    public async Task 無い部屋には入れない()
    {
        var c = await ConnectAsync("C");
        Assert.False(await c.JoinAsync("0000x"));
        Assert.NotNull(c.Message);
        Assert.Null(c.Room);
    }
}
