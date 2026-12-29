using System.Diagnostics;
using Mahjong.Core;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>CPU は打牌と鳴き(ポンなど)の前に間をあけ、パスはすぐ返す。</summary>
public class CpuAgentDelayTests
{
    private sealed class Fixed(CallDecision decision) : IPlayerAgent
    {
        public Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options) => Task.FromResult(TurnAction.Discard(options.Discards[0]));
        public Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options) => Task.FromResult(decision);
    }

    private static async Task<long> CallMs(CallDecision decision)
    {
        var agent = new CpuAgent(new Fixed(decision), new Gate(), () => 300, CancellationToken.None);
        var options = new CallOptions(new Tile(0), 1, null, true, false, [], false);
        var sw = Stopwatch.StartNew();
        var result = await agent.ChooseCallAsync(null!, options);
        Assert.Equal(decision.Type, result.Type);
        return sw.ElapsedMilliseconds;
    }

    [Fact]
    public async Task ポンは間をあけてから_パスはすぐ()
    {
        Assert.True(await CallMs(CallDecision.Pon()) >= 280);
        Assert.True(await CallMs(CallDecision.Pass) < 200);
    }

    [Fact]
    public void 待ち時間の既定は1秒()
    {
        Assert.Equal(1000, new GameSession(new Mahjong.AI.AgentFactory(), ScoreCalculator.CreateDefault()).CpuDelayMs);
        Assert.Equal(1000, new Mahjong.Online.BattleTiming().CpuDelayMs);
    }
}
