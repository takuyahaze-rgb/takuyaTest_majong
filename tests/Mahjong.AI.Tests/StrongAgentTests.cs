using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.AI.Tests;

/// <summary>Lv4(攻守バランス)・Lv5(最強)のテスト。</summary>
public class StrongAgentTests
{
    private static PlayerView ViewOf(string closed, Action<GameState>? setup = null)
    {
        var state = new GameState(RuleSet.Default) { Wall = new Wall(1) };
        state.Players[0].Hand.Closed.AddRange(TileParser.Parse(closed));
        setup?.Invoke(state);
        return PlayerView.Create(state, 0);
    }

    private static TurnOptions OptionsFor(PlayerView view) =>
        new(view.Closed[^1], null, view.Closed, [], [], [], false);

    [Theory]
    [InlineData(AiLevel.Balanced)]
    [InlineData(AiLevel.Strongest)]
    public async Task 聴牌に取れる打牌を選ぶ(AiLevel level)
    {
        // 北を切れば 8m 嵌張待ちの聴牌
        var view = ViewOf("123m456p789s55m79m4z");
        var action = await new AgentFactory().Create(level).ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal((int)TileKind.North, action.Tile!.Value.Kind);
    }

    [Fact]
    public async Task 受け入れが同じなら赤ドラを残す()
    {
        // 赤5萬と5筒のどちらを切っても単騎待ちの聴牌(受け入れ 3 枚)。赤ドラを残して 5筒を切る
        var view = ViewOf("123m456p789s111s0m5p");
        var action = await new AgentFactory().Create(AiLevel.Balanced).ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal(TileParser.ParseOne("5p").Kind, action.Tile!.Value.Kind);
    }

    [Fact]
    public async Task 手が遠いときはリーチ者の現物を切ってオリる()
    {
        var view = ViewOf("147m258p369s1234z5p", state =>
        {
            var riichi = state.Players[1];
            riichi.IsRiichi = true;
            riichi.River.Add(new Tile(TileParser.ParseOne("5p").Kind * 4 + 3), isTsumogiri: false, isRiichiTile: true);
        });
        var action = await new AgentFactory().Create(AiLevel.Strongest).ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal(TileParser.ParseOne("5p").Kind, action.Tile!.Value.Kind);
    }

    [Fact]
    public async Task 役牌はポンする()
    {
        var view = ViewOf("55z123m456p789s1s4z");
        var white = new Tile(TileParser.ParseOne("白").Id + 3);
        var decision = await new AgentFactory().Create(AiLevel.Strongest).ChooseCallAsync(view, new CallOptions(white, 3, null, true, false, [], false));
        Assert.Equal(CallType.Pon, decision.Type);
    }

    [Theory]
    [InlineData(AiLevel.Balanced)]
    [InlineData(AiLevel.Strongest)]
    public async Task 半荘を回しても例外なく終わる(AiLevel level)
    {
        var factory = new AgentFactory();
        for (int g = 0; g < 4; g++)
        {
            var agents = Enumerable.Range(0, 4).Select(i => factory.Create(i % 2 == 0 ? level : AiLevel.Defensive)).ToArray();
            var result = await new GameEngine(agents, seed: 500 + g).PlayAsync();
            Assert.Equal(100000, result.FinalScores.Sum());
        }
    }
}
