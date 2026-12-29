using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.AI.Tests;

/// <summary>3 人打ちでも、どの強さの AI も最後まで打てることを確かめる。</summary>
public class SanmaAgentTests
{
    /// <summary>北を抜いた回数を数える観測者。</summary>
    private sealed class KitaCounter : IGameObserver
    {
        public int Count { get; private set; }
        public void OnEvent(GameEvent e) { if (e is KitaDeclared) Count++; }
    }

    [Theory]
    [InlineData(AiLevel.Random)]
    [InlineData(AiLevel.Efficiency)]
    [InlineData(AiLevel.Defensive)]
    [InlineData(AiLevel.Balanced)]
    [InlineData(AiLevel.Strongest)]
    public async Task 三人打ちの半荘を例外なく打ち切り北も抜く(AiLevel level)
    {
        var factory = new AgentFactory();
        var counter = new KitaCounter();
        for (int g = 0; g < 3; g++)
        {
            var agents = Enumerable.Range(0, 3).Select(i => factory.Create(level, seed: g * 10 + i)).ToArray();
            var engine = new GameEngine(agents, seed: 500 + g, RuleSet.Sanma);
            engine.AddObserver(counter);
            var result = await engine.PlayAsync();
            Assert.Equal(105000, result.FinalScores.Sum());
        }
        Assert.True(counter.Count > 0, "北を一度も抜きませんでした");
    }

    [Fact]
    public void 三人打ちでは萬子の2から8は見えない牌として数えない()
    {
        var state = new GameState(RuleSet.Sanma) { Wall = new Wall(1, RuleSet.Sanma) };
        state.Players[0].Hand.Closed.AddRange(TileParser.Parse("19m123p456p789s11z"));
        var unseen = AiUtil.UnseenCounts(PlayerView.Create(state, 0));
        Assert.All(Enumerable.Range(1, 7), k => Assert.Equal(0, unseen[k]));
        Assert.Equal(3, unseen[0]);
    }

    private static (PlayerView View, TurnOptions Options) KitaTurn(string hand)
    {
        var state = new GameState(RuleSet.Sanma) { Wall = new Wall(1, RuleSet.Sanma) };
        var tiles = TileParser.Parse(hand);
        state.Players[0].Hand.Closed.AddRange(tiles);
        var view = PlayerView.Create(state, 0);
        return (view, new TurnOptions(tiles[^1], null, tiles, [], [], [], false, CanKita: true));
    }

    [Fact]
    public void 浮いている北は抜く()
    {
        var (view, o) = KitaTurn("123p456p789p12s4z99s");
        Assert.True(AiUtil.ShouldKita(view, o));
    }

    [Fact]
    public void 北を雀頭に使っていて抜くと聴牌が崩れるときは抜かない()
    {
        // 9s を切れば 3s 待ちの聴牌。北を抜くと雀頭がなくなり 1 向聴に戻る
        var (view, o) = KitaTurn("123p456p789p12s44z9s");
        Assert.False(AiUtil.ShouldKita(view, o));
    }
}
