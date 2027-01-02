using System.Collections.Concurrent;
using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Online;
using Microsoft.AspNetCore.SignalR;

namespace Mahjong.Server;

/// <summary>
/// 対戦モードの窓口。ブラウザは playerId(ブラウザに保存した ID)で名乗り、つなぎ直しても同じ席に戻れる。
/// </summary>
public sealed class BattleHub(RoomRegistry rooms, OwnerKey ownerKey) : Hub
{
    /// <summary>部屋を作って入る。</summary>
    public JoinResult CreateRoom(string playerId, string name)
    {
        var room = rooms.Create();
        return rooms.Join(room, Context.ConnectionId, playerId, name, asHost: true);
    }

    /// <summary>部屋番号の部屋に入る(同じ playerId なら、つなぎ直し)。</summary>
    public JoinResult JoinRoom(string code, string playerId, string name)
    {
        var room = rooms.Find(code);
        return room is null
            ? new JoinResult(null, "その番号の部屋は見つかりません。番号を確かめてください。")
            : rooms.Join(room, Context.ConnectionId, playerId, name, asHost: false);
    }

    public bool UpdateSettings(BattleSettings settings) =>
        rooms.Current(Context.ConnectionId) is var (room, id) && room.UpdateSettings(id, settings);

    /// <summary>対局を始める。<paramref name="seed"/> は管理者が URL(?seed=…)で決めたシード(null ならランダム)。</summary>
    public bool StartGame(int? seed) =>
        rooms.Current(Context.ConnectionId) is var (room, id) && room.Start(id, seed);

    public void SubmitTurn(TurnAction action)
    {
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.SubmitTurn(id, action);
    }

    public void SubmitCall(CallDecision decision)
    {
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.SubmitCall(id, decision);
    }

    public void Ready()
    {
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.Ready(id);
    }

    public void SetAiSupport(bool on)
    {
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.SetAiSupport(id, on);
    }

    /// <summary>
    /// 管理者の合言葉を確かめ、合っていれば席の見た目と声(<paramref name="style"/>。null は「みんなには見せない」)を部屋の全員に送る。
    /// 返り値は合言葉が合っていたか(ブラウザはこれで管理者の設定を出すかを決める)。部屋に入る前でも確かめられる。
    /// </summary>
    public bool SetSeatStyle(string key, SeatStyle? style)
    {
        if (!ownerKey.Matches(key)) return false;
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.SetStyle(id, style);
        return true;
    }

    /// <summary>
    /// 管理者の合言葉を確かめ、合っていれば部屋の CPU の強さ(席 0〜3 の順に Lv1〜5)を変える。対局中でも変えられる。返り値は合言葉が合っていたか。
    /// </summary>
    public bool SetCpuLevels(string key, int[]? levels)
    {
        if (!ownerKey.Matches(key)) return false;
        if (levels is null || levels.Length > 4) return true;
        if (rooms.Current(Context.ConnectionId) is var (room, _))
            room.SetCpuLevels(levels.Select(l => (Mahjong.AI.AiLevel)l).ToArray());
        return true;
    }

    /// <summary>
    /// 管理者の合言葉を確かめ、合っていればその席(部屋の席の番号)の人を特別なオートにする(<paramref name="forced"/> が null ならやめる)。
    /// 自分の席は選べない。返り値は合言葉が合っていたか。
    /// </summary>
    public bool SetForcedAuto(string key, int seat, ForcedAuto? forced)
    {
        if (!ownerKey.Matches(key)) return false;
        if (rooms.Current(Context.ConnectionId) is var (room, id) && room.StateFor(id) is { } state && state.YourSeat != seat)
            room.SetForcedAuto(seat, forced, id);
        return true;
    }

    /// <summary>
    /// 管理者の合言葉を確かめ、合っていれば対局を一時停止する・再開する(<paramref name="paused"/>)。止まっている間は誰も打てず、制限時間も進まない。
    /// 再開できるのも管理者だけ。返り値は合言葉が合っていたか。
    /// </summary>
    public bool SetPaused(string key, bool paused)
    {
        if (!ownerKey.Matches(key)) return false;
        if (rooms.Current(Context.ConnectionId) is var (room, id))
        {
            if (paused) room.Pause(id);
            else room.Resume();
        }
        return true;
    }

    /// <summary>自分の特別なオートを解除する(管理者が「解除できる」にしたとき・時間切れで切り替わったときだけ)。返り値は解除したか。</summary>
    public bool ReleaseForcedAuto() =>
        rooms.Current(Context.ConnectionId) is var (room, id) && room.ReleaseForcedAuto(id);

    /// <summary>自分の席の近くに出すアイコンを選ぶ(誰でも。null で外す)。</summary>
    public void SetIcon(string? iconId)
    {
        if (rooms.Current(Context.ConnectionId) is var (room, id)) room.SetIcon(id, iconId);
    }

    /// <summary>対局中にスタンプを出す。返り値は出せたか(続けて出しすぎたとき・知らない ID は断る)。</summary>
    public bool SendStamp(string stampId) =>
        rooms.Current(Context.ConnectionId) is var (room, id) && room.SendStamp(id, stampId);

    /// <summary>待機画面で、部屋主が手で入れたスコアシート(別の日の対局の点など)を部屋に預ける。返り値は預けられたか(部屋主だけ。対局中・中身がおかしいときは断る)。</summary>
    public bool SetManualScoreBook(ManualScoreBook book) =>
        rooms.Current(Context.ConnectionId) is var (room, id) && room.SetManualScoreBook(id, book);

    public void LeaveRoom() => rooms.Leave(Context.ConnectionId);

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        rooms.Disconnect(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}

/// <summary>
/// 部屋の一覧と、接続(SignalR の ConnectionId)と人(playerId)の対応を持つ。部屋の人への送信もここで行う。
/// </summary>
public sealed class RoomRegistry(IHubContext<BattleHub> hub, AgentFactory factory, ScoreCalculator calculator, BattleTiming timing, ILogger<RoomRegistry> logger)
    : IBattleSender
{
    private readonly ConcurrentDictionary<string, BattleRoom> _rooms = new();
    private readonly ConcurrentDictionary<string, (string Code, string PlayerId)> _connections = new();
    private readonly ConcurrentDictionary<string, string> _playerConnections = new();   // playerId → ConnectionId

    public int Count => _rooms.Count;

    public BattleRoom Create()
    {
        while (true)
        {
            string code = Random.Shared.Next(1000, 10000).ToString();
            var room = new BattleRoom(code, this, factory, calculator, timing);
            if (_rooms.TryAdd(code, room))
            {
                logger.LogInformation("部屋 {Code} を作成", code);
                return room;
            }
        }
    }

    public BattleRoom? Find(string code) => _rooms.GetValueOrDefault((code ?? "").Trim());

    public JoinResult Join(BattleRoom room, string connectionId, string playerId, string name, bool asHost)
    {
        if (string.IsNullOrWhiteSpace(playerId) || playerId.Length > 64) return new JoinResult(null, "ID が正しくありません。");
        // 前に別の部屋にいたら出る
        if (_connections.TryGetValue(connectionId, out var old) && old.Code != room.Code) Leave(connectionId);
        _connections[connectionId] = (room.Code, playerId);
        _playerConnections[playerId] = connectionId;
        var result = room.Join(playerId, name, asHost);
        if (result.Error is not null) _connections.TryRemove(connectionId, out _);
        else if (room.SnapshotFor(playerId) is { } snapshot) SendSnapshot(playerId, snapshot);   // 対局中につなぎ直したとき
        return result;
    }

    /// <summary>その接続が入っている部屋と、その人の ID。</summary>
    public (BattleRoom Room, string PlayerId)? Current(string connectionId) =>
        _connections.TryGetValue(connectionId, out var c) && Find(c.Code) is { } room ? (room, c.PlayerId) : null;

    public void Leave(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var c)) return;
        Find(c.Code)?.Leave(c.PlayerId);
        RemoveIfEmpty(c.Code);
    }

    public void Disconnect(string connectionId)
    {
        if (!_connections.TryRemove(connectionId, out var c)) return;
        // 別の接続でつなぎ直していたら、古い接続の切断は無視する
        if (_playerConnections.TryGetValue(c.PlayerId, out var now) && now != connectionId) return;
        Find(c.Code)?.Disconnect(c.PlayerId);
    }

    /// <summary>使われなくなった部屋を片付ける。</summary>
    public void CleanUp()
    {
        foreach (var (code, room) in _rooms)
        {
            var idle = DateTime.UtcNow - room.LastActivityUtc;
            if ((room.IsEmpty && idle > TimeSpan.FromMinutes(10)) || idle > TimeSpan.FromHours(3))
            {
                room.Close();
                _rooms.TryRemove(code, out _);
                logger.LogInformation("部屋 {Code} を片付けました", code);
            }
        }
    }

    private void RemoveIfEmpty(string code)
    {
        if (Find(code) is { IsEmpty: true, IsPlaying: false } room && _rooms.TryRemove(code, out _))
        {
            room.Close();
            logger.LogInformation("部屋 {Code} を閉じました(誰もいない)", code);
        }
    }

    // ───── 送信(IBattleSender) ─────

    public void SendRoom(string playerId, RoomState state) => Send(playerId, BattleHubNames.RoomUpdated, state);

    public void SendSnapshot(string playerId, BattleSnapshot snapshot) => Send(playerId, BattleHubNames.SnapshotUpdated, snapshot);

    private void Send(string playerId, string method, object payload)
    {
        if (!_playerConnections.TryGetValue(playerId, out var connectionId)) return;
        _ = hub.Clients.Client(connectionId).SendAsync(method, payload);
    }
}

/// <summary>1 分ごとに、使われなくなった部屋を片付ける。</summary>
public sealed class RoomCleaner(RoomRegistry rooms) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
            catch (OperationCanceledException) { return; }
            rooms.CleanUp();
        }
    }
}
