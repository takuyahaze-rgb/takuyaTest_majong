using System.Collections.Concurrent;
using System.Text.Json;
using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;
using Mahjong.Online;

namespace Mahjong.Online.Tests;

/// <summary>
/// 送った内容を記録する送り先。<see cref="AutoPlay"/> を有効にすると、ブラウザの代わりに自動で打つ
/// (打牌はツモ切り、鳴き・ロンはパス、局の結果では「次へ」)。
/// </summary>
internal sealed class FakeSender : IBattleSender
{
    public BattleRoom? Room { get; set; }
    public HashSet<string> AutoPlay { get; } = new();
    /// <summary>北を抜けるときは北抜きを押す人(AutoPlay の人のうち)。</summary>
    public HashSet<string> KitaPlayers { get; } = new();
    /// <summary>自分が北を抜いた画面が届いた人。</summary>
    public ConcurrentDictionary<string, bool> OwnKitaSeen { get; } = new();
    public ConcurrentDictionary<string, BattleSnapshot> Snapshots { get; } = new();
    /// <summary>人ごとの、届いた画面の数。</summary>
    public ConcurrentDictionary<string, int> SnapshotCounts { get; } = new();
    public ConcurrentDictionary<string, RoomState> Rooms { get; } = new();
    public ConcurrentQueue<string> Json { get; } = new();
    public bool RecordJson { get; set; }

    public void SendRoom(string playerId, RoomState room) => Rooms[playerId] = room;

    public void SendSnapshot(string playerId, BattleSnapshot s)
    {
        // 別々のスレッドから送った画面は届く順が入れ替わることがあるので、ブラウザと同じく番号の新しい画面だけを覚える
        Snapshots.AddOrUpdate(playerId, s, (_, old) => s.Version >= old.Version ? s : old);
        SnapshotCounts.AddOrUpdate(playerId, 1, (_, n) => n + 1);
        if (s.View?.Players[0].KitaCount > 0) OwnKitaSeen[playerId] = true;
        if (RecordJson) Json.Enqueue(JsonSerializer.Serialize(s, BattleJson.Options));
        if (Room is not { } room || !AutoPlay.Contains(playerId)) return;
        // 送ってきたスレッドの中で操作すると入れ子になるので、別のスレッドで操作する
        if (s.Turn is { CanKita: true } && KitaPlayers.Contains(playerId)) _ = Task.Run(() => room.SubmitTurn(playerId, TurnAction.Kita()));
        else if (s.Turn is { } t) _ = Task.Run(() => room.SubmitTurn(playerId, RemoteDiscard(t)));
        else if (s.Call is not null) _ = Task.Run(() => room.SubmitCall(playerId, CallDecision.Pass));
        else if (s.RoundResult is not null && s.IsResultReady && !s.WaitingForOthers) _ = Task.Run(() => room.Ready(playerId));
    }

    private static TurnAction RemoteDiscard(TurnOptions o) =>
        TurnAction.Discard(o.DrawnTile is Tile d && o.Discards.Any(x => x.Id == d.Id) ? d : o.Discards[^1]);
}

/// <summary>SignalR と同じ JSON の設定(既定の Web 用設定)。</summary>
internal static class BattleJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}

public class BattleRoomTests
{
    private static readonly BattleTiming Fast = new()
    {
        CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0,
    };

    private static (BattleRoom Room, FakeSender Sender) NewRoom(BattleTiming? timing = null)
    {
        var sender = new FakeSender();
        var room = new BattleRoom("1234", sender, new AgentFactory(), timing: timing ?? Fast);
        sender.Room = room;
        return (room, sender);
    }

    private static async Task WaitUntilAsync(Func<bool> done, int timeoutMs = 60_000)
    {
        var limit = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!done())
        {
            if (DateTime.UtcNow > limit) throw new TimeoutException("時間内に終わりませんでした");
            await Task.Delay(20);
        }
    }

    [Fact]
    public void 入った順に席が決まり最初の人が部屋を作った人になる()
    {
        var (room, _) = NewRoom();
        var a = room.Join("a", "あい");
        var b = room.Join("b", "  ");
        Assert.Equal(0, a.Room!.YourSeat);
        Assert.True(a.Room.IsHost);
        Assert.Equal(1, b.Room!.YourSeat);
        Assert.False(b.Room.IsHost);
        Assert.Equal("ゲスト", room.StateFor("b")!.Seats[1].Name);   // 名前が空ならゲスト
    }

    [Fact]
    public void 同じ名前の人には後ろに番号が付く()
    {
        var (room, _) = NewRoom();
        room.Join("a", "");
        room.Join("b", "ゲスト");
        room.Join("c", "  ");
        room.Join("d", "ゲスト2");
        Assert.Equal(["ゲスト", "ゲスト2", "ゲスト3", "ゲスト22"], room.StateFor("a")!.Seats.Select(s => s.Name).ToList());

        // つなぎ直しても番号は変わらない
        room.Join("b", "ゲスト");
        Assert.Equal("ゲスト2", room.StateFor("b")!.Seats[1].Name);

        // 12 文字の名前は、後ろを削って番号を付ける
        room.Leave("c");
        room.Leave("d");
        room.Join("e", "あいうえおかきくけこさし");
        room.Join("f", "あいうえおかきくけこさし");
        Assert.Equal("あいうえおかきくけこさし", room.StateFor("e")!.Seats[2].Name);
        Assert.Equal("あいうえおかきくけこさ2", room.StateFor("f")!.Seats[3].Name);
    }

    [Fact]
    public void CPU1という名前の人がいてもCPUの名前と重ならない()
    {
        var (room, sender) = NewRoom();
        room.Join("a", "CPU1");
        Assert.True(room.Start("a", seed: 1));
        Assert.Equal(["CPU1", "CPU2", "CPU3", "CPU4"], sender.Snapshots["a"].SeatNames);
        room.Close();
    }

    [Fact]
    public void 五人目は入れない()
    {
        var (room, _) = NewRoom();
        for (int i = 0; i < 4; i++) Assert.Null(room.Join($"p{i}", $"P{i}").Error);
        Assert.NotNull(room.Join("p5", "P5").Error);
    }

    [Fact]
    public void 設定を変えられるのは部屋を作った人だけで選べない値は直す()
    {
        var (room, sender) = NewRoom();
        room.Join("a", "A");
        room.Join("b", "B");
        Assert.False(room.UpdateSettings("b", new BattleSettings(GameLength.Hanchan, 30)));
        Assert.True(room.UpdateSettings("a", new BattleSettings(GameLength.Hanchan, 99) { CpuLevels = [AiLevel.Defensive, (AiLevel)99] }));
        Assert.Equal(15, room.Settings.TimeLimitSeconds);   // 99 秒は選べないので 15 秒に直す
        Assert.Equal(GameLength.Hanchan, sender.Rooms["b"].Settings.Length);
        // CPU の強さは席ごと。足りない分・知らない値は Lv2 に直す
        Assert.Equal([AiLevel.Defensive, AiLevel.Efficiency, AiLevel.Efficiency, AiLevel.Efficiency], room.Settings.CpuLevels);
        Assert.Equal(AiLevel.Strongest, room.Settings.WithCpuLevel(2, AiLevel.Strongest).CpuLevelOf(2));
        Assert.Equal(AiLevel.Defensive, room.Settings.WithCpuLevel(2, AiLevel.Strongest).CpuLevelOf(0));
    }

    [Fact]
    public async Task 管理者は対局中でもCPUの強さを変えられ_待機画面の設定にも入る()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        room.SetCpuLevels([AiLevel.Random, AiLevel.Strongest]);   // 対局の前(足りない分はそのまま)
        Assert.Equal([AiLevel.Random, AiLevel.Strongest, AiLevel.Efficiency, AiLevel.Efficiency], room.Settings.CpuLevels);
        Assert.True(room.Start("a", seed: 5));
        room.SetCpuLevels([AiLevel.Random, AiLevel.Defensive, (AiLevel)99, AiLevel.Balanced]);   // 対局中。知らない値は Lv2 に直す
        Assert.Equal([AiLevel.Random, AiLevel.Defensive, AiLevel.Efficiency, AiLevel.Balanced], sender.Rooms["a"].Settings.CpuLevels);
        await WaitUntilAsync(() => !room.IsPlaying);   // 入れ替えた AI で最後まで打てる
        Assert.Null(sender.Snapshots["a"].Error);
        Assert.NotNull(sender.Snapshots["a"].FinalResult);
    }

    [Fact]
    public async Task 管理者が特別なオートにした人はAIが代わりに打ち_解除できない設定なら本人は解除できない()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.Join("b", "B");   // 何も操作しない(制限時間なしなので、オートにしないと止まる)
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.False(room.SetForcedAuto(2, new ForcedAuto(5)));   // 人のいない席は選べない
        Assert.True(room.Start("a", seed: 11));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("b", out var s) && (s.Turn is not null || s.Call is not null));

        Assert.True(room.SetForcedAuto(1, new ForcedAuto(9, CanRelease: false, ByTimeout: true)));   // 強さは Lv1〜5 に直し、時間切れの印は付けない
        Assert.Equal(new ForcedAuto(5, false), sender.Rooms["a"].Seats[1].Forced);
        Assert.Equal(new ForcedAuto(5, false), sender.Snapshots["b"].Forced);
        Assert.Null(sender.Rooms["a"].Seats[0].Forced);
        Assert.False(room.ReleaseForcedAuto("b"));   // 本人は解除できない
        await WaitUntilAsync(() => !room.IsPlaying);   // 「次へ」を押さなくても、オートの人は押したことにして最後まで進む
        Assert.Null(sender.Snapshots["b"].Error);
        Assert.NotNull(sender.Snapshots["b"].FinalResult);

        Assert.True(room.SetForcedAuto(1, new ForcedAuto(3, CanRelease: true)));
        Assert.True(room.ReleaseForcedAuto("b"));   // 解除できる設定なら本人が解除できる
        Assert.Null(sender.Rooms["a"].Seats[1].Forced);
        Assert.True(room.SetForcedAuto(1, new ForcedAuto(3)));
        Assert.True(room.SetForcedAuto(1, null));   // 管理者がやめる
        Assert.Null(sender.Snapshots["b"].Forced);
    }

    [Fact]
    public async Task 一時停止すると誰も打たず操作も受け付けず_再開すると最後まで進む()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.Join("b", "B");
        Assert.False(room.Pause("a"));   // 対局が始まる前は止めない
        Assert.True(room.SetForcedAuto(1, new ForcedAuto(3)));   // b は AI に打たせる(止めている間は AI も打たない)
        Assert.True(room.Start("a", seed: 11));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("a", out var s) && s.View is not null);

        Assert.True(room.Pause("a"));
        Assert.True(room.IsPaused);
        var paused = sender.Snapshots["a"];
        Assert.True(paused.Paused);
        Assert.Null(paused.Turn);   // 止まっている間はボタンも残り時間も出さない
        Assert.Null(paused.Call);
        Assert.Null(paused.RemainingMs);
        Assert.True(sender.Snapshots["b"].Paused);
        await Task.Delay(300);   // 止める直前に打ち始めていた分が終わるのを待つ
        int before = sender.SnapshotCounts["a"];
        await Task.Delay(600);
        Assert.Equal(before, sender.SnapshotCounts["a"]);   // 誰も打たないので、画面は送られない
        Assert.True(room.IsPlaying);

        Assert.True(room.Resume());
        Assert.False(room.Resume());   // もう動いている
        Assert.False(sender.Snapshots["a"].Paused);
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.NotNull(sender.Snapshots["a"].FinalResult);
        Assert.Null(sender.Snapshots["a"].Error);
    }

    [Fact]
    public async Task 一時停止している間は制限時間が減らない()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0,
            TimeLimitMsOverride = 1500, BankMsOverride = 0,
        });
        room.Join("a", "A");   // 何も操作しない
        Assert.True(room.Start("a", seed: 7));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("a", out var s) && (s.Turn is not null || s.Call is not null));
        Assert.True(room.Pause("a"));
        await Task.Delay(2500);   // 制限時間より長く止める
        room.SubmitTurn("a", TurnAction.Discard(new Tile(0)));   // 止まっている間の操作は受け付けない(画面を送り直すだけ)
        Assert.Null(sender.Rooms["a"].Seats[0].Forced);
        Assert.True(sender.Snapshots["a"].Paused);
        Assert.True(room.Resume());
        var resumed = sender.Snapshots["a"];
        Assert.True(resumed.Turn is not null || resumed.Call is not null);   // 時間切れにならず、まだ自分が選ぶ番
        Assert.InRange(resumed.RemainingMs ?? -1, 1, 1500);   // 止めていた分は数えない
        room.Close();
    }

    [Fact]
    public async Task 一時停止した管理者が抜けたら再開する()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 11));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("b", out var s) && s.View is not null);
        Assert.True(room.Pause("b"));
        room.Leave("a");   // ほかの人が抜けても止まったまま
        Assert.True(room.IsPaused);
        room.Disconnect("b");   // 止めた管理者が切断した
        Assert.False(room.IsPaused);
        room.Close();
    }

    [Fact]
    public async Task 解除できないオートにした管理者が抜けたら_本人が解除できるようになる()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.Join("b", "B");
        room.Join("c", "C");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 11));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("b", out var s) && s.View is not null);
        Assert.True(room.SetForcedAuto(1, new ForcedAuto(4, CanRelease: false), byPlayerId: "c"));
        Assert.False(room.ReleaseForcedAuto("b"));
        room.Leave("a");   // ほかの人が抜けても変わらない
        Assert.False(room.ReleaseForcedAuto("b"));
        room.Disconnect("c");   // オートにした管理者が切断した
        Assert.Equal(new ForcedAuto(4, CanRelease: true), sender.Rooms["b"].Seats[1].Forced);
        Assert.True(room.ReleaseForcedAuto("b"));
        room.Close();
    }

    [Fact]
    public async Task 時間切れのツモ切りが2回続くとCPUに切り替わり_自分で打つに戻せて_次の対局では戻っている()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 1, TimeLimitGraceMs = 0,
            TimeLimitMsOverride = 5, BankMsOverride = 0,
        });
        room.Join("a", "A");   // 何も操作しない
        Assert.True(room.Start("a", seed: 7));
        await WaitUntilAsync(() => sender.Rooms["a"].Seats[0].Forced is not null);
        Assert.Equal(new ForcedAuto(ForcedAuto.TimeoutLevel, CanRelease: true, ByTimeout: true), sender.Rooms["a"].Seats[0].Forced);
        Assert.True(room.ReleaseForcedAuto("a"));   // 「解除して自分で打つ」
        Assert.Null(sender.Rooms["a"].Seats[0].Forced);
        await WaitUntilAsync(() => !room.IsPlaying);   // また時間切れが続けば CPU に切り替わり、最後まで進む
        Assert.NotNull(sender.Snapshots["a"].FinalResult);

        Assert.True(sender.Rooms["a"].Seats[0].Forced is { ByTimeout: true });   // 解除したあとも時間切れが続いたので、また CPU に切り替わっている
        Assert.True(room.Start("a", seed: 7));   // 次の対局では、時間切れで切り替えた分は戻す
        Assert.Null(sender.Rooms["a"].Seats[0].Forced);
        room.Close();
    }

    [Fact]
    public async Task 自分で打てば時間切れの数えは0に戻る()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 1, TimeLimitGraceMs = 0,
            TimeLimitMsOverride = 2000, BankMsOverride = 0,
        });
        sender.AutoPlay.Add("a");   // すぐ打つ
        room.Join("a", "A");
        Assert.True(room.Start("a", seed: 7));
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.Null(sender.Rooms["a"].Seats[0].Forced);   // 時間切れにならないので、CPU には切り替わらない
    }

    [Fact]
    public void 部屋を作った人が出たら次の人に任せる()
    {
        var (room, _) = NewRoom();
        room.Join("a", "A");
        room.Join("b", "B");
        room.Leave("a");
        Assert.True(room.StateFor("b")!.IsHost);
    }

    [Fact]
    public async Task 対局中に出た人の席は対局が終わったら新しい人が座れる()
    {
        var (room, sender) = NewRoom();
        foreach (var id in new[] { "a", "b", "c", "d" })
        {
            sender.AutoPlay.Add(id);
            room.Join(id, id.ToUpperInvariant());
        }
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 7));
        room.Leave("d");   // 対局中に出た(CPU が代わりに打つ)
        await WaitUntilAsync(() => !room.IsPlaying);

        var e = room.Join("e", "E");
        Assert.Null(e.Error);
        Assert.Equal(3, e.Room!.YourSeat);
    }

    [Fact]
    public async Task 二人と空席のCPUで最後まで対局できる()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 42));
        await WaitUntilAsync(() => !room.IsPlaying);

        var final = sender.Snapshots["a"].FinalResult;
        Assert.NotNull(final);
        Assert.Equal(100_000, final!.FinalScores.Sum());
        // b から見ると、b が席 0 になるよう回してある
        var fromB = sender.Snapshots["b"].FinalResult!;
        Assert.Equal(final.FinalScores[1], fromB.FinalScores[0]);
        Assert.Equal(["B", "CPU1", "CPU2", "A"], sender.Snapshots["b"].SeatNames);
        Assert.Null(sender.Snapshots["a"].Error);
    }

    [Fact]
    public async Task 終局のあとは部屋主でなくても続けて対局を始められ_部屋主が抜けたら残りの人が部屋主になる()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        sender.AutoPlay.Add("c");
        room.Join("a", "A");
        room.Join("b", "B");
        room.Join("c", "C");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.False(room.Start("b", seed: 42));   // 最初の対局は部屋主だけが始められる
        Assert.True(room.Start("a", seed: 42));
        await WaitUntilAsync(() => !room.IsPlaying);

        Assert.True(room.Start("b", seed: 43));   // 終局のあとは、部屋主でない B も「続けて対局する」を押せる
        await WaitUntilAsync(() => !room.IsPlaying);

        // 終局の画面で部屋主が抜けたら、残りの人が部屋主になり、その人も続けて始められる
        room.Leave("a");
        Assert.True(sender.Rooms["b"].Seats.Single(s => s.Name == "B").IsHost);
        Assert.True(room.Start("c", seed: 44));
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.Null(sender.Snapshots["b"].Error);
    }

    [Fact]
    public async Task 部屋主でない人が続けて対局を始めても_部屋主のシードを使う()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 42));   // 部屋主の URL のシード
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.True(room.Start("b", seed: null));   // B の URL にはシードが無い
        Assert.Equal(42, sender.Snapshots["b"].Seed);
        await WaitUntilAsync(() => !room.IsPlaying);
    }

    [Fact]
    public async Task 同じ部屋で続けて対局すると_終局のたびにスコアシートに1行ずつ足される()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 42));
        Assert.Empty(sender.Snapshots["a"].ScoreBook);   // 対局中はまだ無い
        await WaitUntilAsync(() => !room.IsPlaying);
        var first = Assert.Single(sender.Snapshots["b"].ScoreBook);
        Assert.Equal(["A", "B", "CPU1", "CPU2"], first.Names);   // 席の順のまま(受け取る人に合わせて回さない)
        Assert.Equal(["p1", "p2", "cpu:CPU1", "cpu:CPU2"], first.Keys);   // 人は入った順の番号(つなぎ直しの ID は送らない)
        Assert.Equal(25000, first.StartingPoints);
        Assert.Equal(100000, first.FinalScores.Sum());
        Assert.True(first.StartedUtc is DateTime s0 && first.EndedUtc is DateTime e0 && s0 <= e0);   // スコアシートの日付の「〇:〇〇～〇:〇〇」

        Assert.True(room.Start("b", seed: null));
        Assert.Empty(sender.Snapshots["a"].ScoreBook);   // 対局中の画面には付けない(1 手ごとの画面を軽くする)
        Assert.Single(room.ScoreBook);   // 次の対局が始まっても、前の記録は部屋に残る
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.Equal(2, sender.Snapshots["a"].ScoreBook.Count);
        Assert.Equal(2, room.ScoreBook.Count);
        Assert.Equal(sender.Snapshots["a"].FinalResult!.RoundsPlayed, room.ScoreBook[1].RoundsPlayed);
        Assert.Equal(["p1", "p2", "cpu:CPU1", "cpu:CPU2"], room.ScoreBook[1].Keys);   // 同じ人は同じ番号のまま
    }

    [Fact]
    public async Task 部屋主が手で入れたスコアシートは前に置かれ_対局した行はその後ろに足される()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        var manual = new ScoreBookEntry(["A", "B", "CPU1", "CPU2"], [35000, 20000, 25000, 20000], 25000, 0);
        Assert.False(room.SetManualScoreBook("b", new ManualScoreBook([manual], null)));   // 部屋主だけ
        Assert.False(room.SetManualScoreBook("a", new ManualScoreBook([manual with { Names = ["A", "", "C", "D"] }], null)));   // 名前が空
        Assert.False(room.SetManualScoreBook("a", new ManualScoreBook([manual with { Names = ["A", "B"], FinalScores = [1, 2] }], null)));   // 2 人
        Assert.False(room.SetManualScoreBook("a", new ManualScoreBook(Enumerable.Repeat(manual, ManualScoreBook.MaxRows + 1).ToList(), null)));
        Assert.False(room.SetManualScoreBook("a", new ManualScoreBook([manual], "1234567890123")));   // 部屋番号が長すぎる
        Assert.True(room.SetManualScoreBook("a", new ManualScoreBook([manual, manual], "0927")));
        var state = room.StateFor("b")!;
        Assert.Equal(2, state.ManualScoreBook.Count);
        Assert.True(state.ManualScoreBook[0].IsManual);
        Assert.Equal("0927", state.ScoreBookLabel);
        Assert.True(room.SetManualScoreBook("a", new ManualScoreBook([manual], null)));   // 入れ直すと、前に手で入れた行と入れ替わる
        Assert.Single(room.ScoreBook);
        Assert.Null(room.StateFor("a")!.ScoreBookLabel);

        Assert.True(room.Start("a", seed: 42));
        Assert.False(room.SetManualScoreBook("a", new ManualScoreBook([], null)));   // 対局中は変えられない
        await WaitUntilAsync(() => !room.IsPlaying);
        var book = sender.Snapshots["a"].ScoreBook;
        Assert.Equal(2, book.Count);   // 1 戦目のあとでもスコアシートが出る(手で入れた行 + 今回)
        Assert.True(book[0].IsManual);
        Assert.False(book[1].IsManual);

        Assert.True(room.SetManualScoreBook("a", new ManualScoreBook([], null)));   // 手で入れた行を消しても、対局した行は残る
        Assert.Single(room.ScoreBook);
        Assert.False(room.ScoreBook[0].IsManual);
    }

    [Fact]
    public async Task 操作しなくても制限時間で自動で打って対局が進む()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 1, TimeLimitGraceMs = 0,
            TimeLimitMsOverride = 5,
            BankMsOverride = 0,
        });
        room.Join("a", "A");   // 何も操作しない
        Assert.True(room.Start("a", seed: 7));
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.NotNull(sender.Snapshots["a"].FinalResult);
    }

    [Fact]
    public async Task 制限時間を超えた分は持ち時間から減り_なくなったら時間切れになる()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 1, TimeLimitGraceMs = 0,
            TimeLimitMsOverride = 20, BankMsOverride = 1000,   // 持ち時間は長めにする(テストが重いときに、確かめる前に使い切らないように)
        });
        room.Join("a", "A");   // 何も操作しない
        Assert.True(room.Start("a", seed: 7));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("a", out var s) && (s.Turn is not null || s.Call is not null));
        var first = sender.Snapshots["a"];
        Assert.Equal(1000, first.BankMs);   // 最初は持ち時間がまるごと残っている
        Assert.True(first.BankSeconds > 0);

        var started = DateTime.UtcNow;
        // 制限時間を過ぎてから送り直した画面では、残り時間が負(過ぎた分)になる(0 にすると持ち時間が減っていないように見える)
        await Task.Delay(120);
        Assert.True(room.SnapshotFor("a") is { RemainingMs: < -50, BankMs: 1000 }, "送り直した画面の残り時間が負になっていない");

        // 1 回目の問い合わせは、制限時間 + 持ち時間を待ってから時間切れになる
        await WaitUntilAsync(() => sender.Snapshots["a"].BankMs == 0);
        Assert.True(DateTime.UtcNow - started >= TimeSpan.FromMilliseconds(500));

        // 持ち時間を使い切ったあとは、制限時間だけで進んで最後まで終わる
        await WaitUntilAsync(() => !room.IsPlaying);
        Assert.NotNull(sender.Snapshots["a"].FinalResult);
    }

    [Fact]
    public void AIサポートを使うかは人ごとに決めてほかの人にも見える()
    {
        var (room, sender) = NewRoom();
        room.Join("a", "A");
        room.Join("b", "B");
        room.SetAiSupport("b", true);
        Assert.False(sender.Rooms["a"].Seats[0].AiSupport);
        Assert.True(sender.Rooms["a"].Seats[1].AiSupport);
        Assert.True(sender.Rooms["b"].Seats[1].AiSupport);
    }

    [Fact]
    public async Task 切断するとCPUが代わりに打ちつなぎ直せば戻れる()
    {
        var (room, sender) = NewRoom(new BattleTiming
        {
            CpuDelayMs = 10, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0,
        });   // CPU に少し間を置かせ、つなぎ直す前に対局が終わらないようにする
        room.Join("a", "A");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));   // 制限時間なし: 切断しないと進まない
        Assert.True(room.Start("a", seed: 3));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("a", out var s) && (s.Turn is not null || s.Call is not null));

        room.Disconnect("a");
        Assert.True(room.IsEmpty);
        await Task.Delay(30);
        var rejoin = room.Join("a", "A");
        Assert.Null(rejoin.Error);
        Assert.True(rejoin.Room!.IsPlaying);

        sender.AutoPlay.Add("a");
        room.Disconnect("a");   // もう一度切断して、最後まで CPU に任せる
        await WaitUntilAsync(() => !room.IsPlaying);
    }

    [Fact]
    public async Task 対局の画面はJSONにして戻しても同じ内容になる()
    {
        var (room, sender) = NewRoom();
        sender.RecordJson = true;
        sender.AutoPlay.Add("a");
        room.Join("a", "A");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        room.Start("a", seed: 11);
        await WaitUntilAsync(() => !room.IsPlaying);

        int withResult = 0;
        foreach (var json in sender.Json)
        {
            var back = JsonSerializer.Deserialize<BattleSnapshot>(json, BattleJson.Options)!;
            Assert.Equal(json, JsonSerializer.Serialize(back, BattleJson.Options));
            if (back.RoundResult is { Wins.Count: > 0 }) withResult++;
        }
        Assert.True(sender.Json.Count > 50);
        Assert.True(withResult > 0, "和了の結果を含む画面がありませんでした");
    }


    // ───── 3 人打ち ─────

    [Fact]
    public void 三人打ちの部屋は席が3つで_4人目は入れない()
    {
        var (room, _) = NewRoom();
        room.Join("a", "A");
        Assert.True(room.UpdateSettings("a", new BattleSettings() with { PlayerCount = 3 }));
        room.Join("b", "B");
        var c = room.Join("c", "C");
        Assert.Equal(3, c.Room!.Seats.Count);
        var d = room.Join("d", "D");
        Assert.Null(d.Room);
        Assert.Contains("最大3人", d.Error);
    }

    [Fact]
    public void 三人打ちに変えると席3の人は空いた席へ移り_4人いると変えられない()
    {
        var (room, _) = NewRoom();
        foreach (var id in new[] { "a", "b", "c", "d" }) room.Join(id, id);
        Assert.False(room.UpdateSettings("a", new BattleSettings() with { PlayerCount = 3 }));

        room.Leave("b");   // 席 1 が空く
        Assert.True(room.UpdateSettings("a", new BattleSettings() with { PlayerCount = 3 }));
        var d = room.StateFor("d")!;
        Assert.Equal(1, d.YourSeat);
        Assert.Equal(["a", "d", "c"], d.Seats.Select(s => s.Name));
    }

    [Fact]
    public async Task 三人打ちで最後まで対局でき_JSONにして戻しても同じ内容になる()
    {
        var (room, sender) = NewRoom();
        sender.RecordJson = true;
        sender.AutoPlay.Add("a");
        sender.AutoPlay.Add("b");
        room.Join("a", "A");
        room.Join("b", "B");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = 3 });
        Assert.True(room.Start("a", seed: 42));
        await WaitUntilAsync(() => !room.IsPlaying);

        var final = sender.Snapshots["a"].FinalResult;
        Assert.NotNull(final);
        Assert.Equal(105_000, final!.FinalScores.Sum());
        Assert.Equal(3, final.Ranking.Count);
        Assert.Equal(["B", "CPU1", "A"], sender.Snapshots["b"].SeatNames);
        Assert.Null(sender.Snapshots["a"].Error);

        bool sawKita = false;
        foreach (var json in sender.Json)
        {
            var back = JsonSerializer.Deserialize<BattleSnapshot>(json, BattleJson.Options)!;
            Assert.Equal(json, JsonSerializer.Serialize(back, BattleJson.Options));
            if (back.View is { } v)
            {
                Assert.Equal(3, v.Players.Count);
                Assert.Equal(3, v.Rules.PlayerCount);
                sawKita |= v.Players.Any(p => p.KitaCount > 0);
            }
        }
        Assert.True(sawKita, "CPU が北を抜いた画面がありませんでした");
    }

    [Fact]
    public void 三人打ちの席の回し方()
    {
        var r = new SeatRotation(2, 3);
        Assert.Equal(0, r.Rel(2));
        Assert.Equal(1, r.Rel(0));
        Assert.Equal(2, r.Rel(1));
        Assert.Equal(["c", "a", "b"], r.List(["a", "b", "c"]));
    }
    [Fact]
    public void 席の回し方()
    {
        var r = new SeatRotation(2);
        Assert.Equal(0, r.Rel(2));
        Assert.Equal(1, r.Rel(3));
        Assert.Equal(2, r.Rel(0));
        Assert.Equal(3, r.Rel(1));
        Assert.Equal(2, r.Abs(0));
        Assert.Equal(["c", "d", "a", "b"], r.List(["a", "b", "c", "d"]));
    }

    [Fact]
    public void ブラウザからの不正な操作は受け付けない()
    {
        var t = new Tile(0);
        var o = new TurnOptions(t, null, [t], [], [], [], false);
        Assert.True(RemotePlayerAgent.IsLegal(o, TurnAction.Discard(t)));
        Assert.False(RemotePlayerAgent.IsLegal(o, TurnAction.Discard(new Tile(5))));
        Assert.False(RemotePlayerAgent.IsLegal(o, TurnAction.Discard(t, riichi: true)));
        Assert.False(RemotePlayerAgent.IsLegal(o, TurnAction.Tsumo()));
        var c = new CallOptions(t, 1, null, CanPon: false, CanDaiminkan: false, [], false);
        Assert.True(RemotePlayerAgent.IsLegal(c, CallDecision.Pass));
        Assert.False(RemotePlayerAgent.IsLegal(c, CallDecision.Ron));
        Assert.False(RemotePlayerAgent.IsLegal(c, CallDecision.Pon()));
    }

    [Fact]
    public void 北を抜けるときだけブラウザからの北抜きを受け付ける()
    {
        var north = new Tile((int)TileKind.North * 4);
        var can = new TurnOptions(north, null, [north], [], [], [], false, CanKita: true);
        var cannot = can with { CanKita = false };
        Assert.True(RemotePlayerAgent.IsLegal(can, TurnAction.Kita()));
        Assert.False(RemotePlayerAgent.IsLegal(cannot, TurnAction.Kita()));
    }

    [Fact]
    public async Task 三人打ちで人が北抜きを押すと北を抜ける()
    {
        var (room, sender) = NewRoom();
        sender.AutoPlay.Add("a");
        sender.KitaPlayers.Add("a");
        room.Join("a", "A");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = 3 });
        Assert.True(room.Start("a", seed: 42));
        await WaitUntilAsync(() => !room.IsPlaying || sender.OwnKitaSeen.ContainsKey("a"));
        Assert.True(sender.OwnKitaSeen.ContainsKey("a"), "人の北抜きが受け付けられませんでした");
        room.Close();
    }

    [Fact]
    public async Task 受け付けない操作を送った人には今の画面を送り直す()
    {
        // ブラウザは操作を送ると次の画面が届くまでボタンを消すので、送り直さないと先へ進めなくなる
        var (room, sender) = NewRoom();
        room.Join("a", "A");
        room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0));
        Assert.True(room.Start("a", seed: 3));
        await WaitUntilAsync(() => sender.Snapshots.TryGetValue("a", out var s) && s.Turn is not null);
        var turn = sender.Snapshots["a"].Turn!;
        Assert.False(turn.CanTsumo);
        int before = sender.SnapshotCounts["a"];
        room.SubmitTurn("a", TurnAction.Tsumo());   // ツモ和了できないのにツモ
        Assert.Equal(before + 1, sender.SnapshotCounts["a"]);
        Assert.NotNull(sender.Snapshots["a"].Turn);   // まだ自分の番
        room.Close();
    }
}
