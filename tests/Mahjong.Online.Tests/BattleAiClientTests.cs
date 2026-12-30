using System.Collections.Concurrent;
using System.Text.Json;
using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Online;

namespace Mahjong.Online.Tests;

/// <summary>
/// ブラウザの「オート」と同じく、届いた画面を JSON で受け取り直してから AI に手を選ばせて送る送り先。
/// AI が例外を出したら記録する(ブラウザでは例外が見えず、その手番のまま止まってしまう)。
/// </summary>
internal sealed class AiClientSender(AiLevel level) : IBattleSender
{
    public BattleRoom? Room { get; set; }
    public HashSet<string> AiPlayers { get; } = new();
    public ConcurrentQueue<string> Errors { get; } = new();
    public ConcurrentDictionary<string, BattleSnapshot> Snapshots { get; } = new();
    private readonly ConcurrentDictionary<string, IPlayerAgent> _agents = new();

    public void SendRoom(string playerId, RoomState room) { }

    public void SendSnapshot(string playerId, BattleSnapshot snapshot)
    {
        Snapshots[playerId] = snapshot;
        if (Room is not { } room || !AiPlayers.Contains(playerId)) return;
        var s = JsonSerializer.Deserialize<BattleSnapshot>(JsonSerializer.Serialize(snapshot, BattleJson.Options), BattleJson.Options)!;
        var agent = _agents.GetOrAdd(playerId, _ => new AgentFactory().Create(level, 1));
        _ = Task.Run(async () =>
        {
            try
            {
                if (s.View is null) return;
                if (s.Call is { } c) room.SubmitCall(playerId, await agent.ChooseCallAsync(s.View, c));
                else if (s.Turn is { } t) room.SubmitTurn(playerId, await agent.ChooseTurnActionAsync(s.View, t));
                else if (s.RoundResult is not null && s.IsResultReady && !s.WaitingForOthers) room.Ready(playerId);
            }
            catch (Exception ex)
            {
                Errors.Enqueue($"{playerId}: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            }
        });
    }
}

public class BattleAiClientTests
{
    [Theory]
    [InlineData(3, AiLevel.Strongest)]
    [InlineData(4, AiLevel.Strongest)]
    [InlineData(3, AiLevel.Defensive)]
    [InlineData(4, AiLevel.Defensive)]
    public async Task JSONで受け取った画面からAIが選んだ手で最後まで打てる(int players, AiLevel level)
    {
        var timing = new BattleTiming { CpuDelayMs = 0, AutoDiscardDelayMs = 0, StartEffectMs = 0, ResultDelayMs = 0, WinResultDelayMs = 0, RoundIntroMs = 0, ReadyTimeoutMs = 60_000, TimeLimitGraceMs = 0 };
        for (int seed = 1; seed <= 12; seed++)
        {
            var sender = new AiClientSender(level);
            var room = new BattleRoom("1", sender, new AgentFactory(), timing: timing);
            sender.Room = room;
            foreach (var id in new[] { "a", "b" }) { sender.AiPlayers.Add(id); room.Join(id, id); }
            room.UpdateSettings("a", new BattleSettings(GameLength.Tonpuu, 0) with { PlayerCount = players });
            Assert.True(room.Start("a", seed));
            var limit = DateTime.UtcNow.AddSeconds(60);
            while (room.IsPlaying && sender.Errors.IsEmpty)
            {
                Assert.True(DateTime.UtcNow < limit, $"seed {seed} が終わらない");
                await Task.Delay(10);
            }
            Assert.True(sender.Errors.IsEmpty, $"seed {seed}: " + string.Join("\n", sender.Errors));
            Assert.Null(sender.Snapshots["a"].Error);
        }
    }
}
