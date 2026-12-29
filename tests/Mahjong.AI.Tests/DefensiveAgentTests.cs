using Mahjong.AI;
using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.AI.Tests;

/// <summary>Lv3(押し引き)のテスト。</summary>
public class DefensiveAgentTests
{
    /// <summary>席 0 の手牌を指定し、席 1 が <paramref name="riverOfRiichi"/> を捨ててリーチしている場面を作る。</summary>
    private static PlayerView ViewWithRiichi(string closed, string riverOfRiichi = "")
    {
        var state = new GameState(RuleSet.Default) { Wall = new Wall(1) };
        state.Players[0].Hand.Closed.AddRange(TileParser.Parse(closed));
        var riichi = state.Players[1];
        riichi.IsRiichi = true;
        foreach (var t in TileParser.Parse(riverOfRiichi))
            riichi.River.Add(new Tile(t.Kind * 4 + 3), isTsumogiri: false, isRiichiTile: false);   // 手牌と別の牌(その種類の 4 枚目)にする
        return PlayerView.Create(state, 0);
    }

    private static TurnOptions OptionsFor(PlayerView view) =>
        new(view.Closed[^1], null, view.Closed, [], [], [], false);

    [Fact]
    public async Task 手が遠いときはリーチ者の現物を切ってオリる()
    {
        // バラバラの手(二向聴以上)。リーチ者の河に 5p があるので、5p を切る
        var view = ViewWithRiichi("147m258p369s1234z5p", riverOfRiichi: "5p");
        var action = await new DefensiveAgent().ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal(TileParser.ParseOne("5p").Kind, action.Tile!.Value.Kind);
    }

    [Fact]
    public async Task 聴牌できるなら危険でも押す()
    {
        // 北を切れば聴牌。9m は現物だが、切ると聴牌を崩すので北を切る
        var view = ViewWithRiichi("123m456p789s55m79m4z", riverOfRiichi: "9m");
        var action = await new DefensiveAgent().ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal((int)TileKind.North, action.Tile!.Value.Kind);
    }

    [Fact]
    public async Task リーチ者がいなければLv2と同じに打つ()
    {
        var state = new GameState(RuleSet.Default) { Wall = new Wall(1) };
        state.Players[0].Hand.Closed.AddRange(TileParser.Parse("123m456p789s11s4z5s"));
        var view = PlayerView.Create(state, 0);
        var lv3 = await new DefensiveAgent().ChooseTurnActionAsync(view, OptionsFor(view));
        var lv2 = await new EfficiencyAgent().ChooseTurnActionAsync(view, OptionsFor(view));
        Assert.Equal(lv2.Tile!.Value.Kind, lv3.Tile!.Value.Kind);
    }

    [Fact]
    public async Task リーチ者がいて聴牌していなければ役牌でも鳴かない()
    {
        var view = ViewWithRiichi("55z123m456p789s1s4z");
        var white = new Tile(TileParser.ParseOne("白").Id + 2);
        var decision = await new DefensiveAgent().ChooseCallAsync(view, new CallOptions(white, 3, null, true, false, [], false));
        Assert.Equal(CallType.Pass, decision.Type);
    }

    [Fact]
    public void 危険度は_現物より筋_筋より無筋が高い()
    {
        var view = ViewWithRiichi("123m", riverOfRiichi: "5m1p");
        var threat = view.Players[1];
        var unseen = AiUtil.UnseenCounts(view);
        int Kind(string s) => TileParser.ParseOne(s).Kind;

        int genbutsu = DefensiveAgent.Danger(Kind("5m"), threat, unseen);
        int suji = DefensiveAgent.Danger(Kind("2m"), threat, unseen);     // 5m の筋
        int halfSuji = DefensiveAgent.Danger(Kind("4p"), threat, unseen); // 1p の片筋
        int musuji = DefensiveAgent.Danger(Kind("5s"), threat, unseen);   // 無筋の真ん中

        Assert.Equal(0, genbutsu);
        Assert.True(genbutsu < suji && suji < halfSuji && halfSuji < musuji, $"{genbutsu} {suji} {halfSuji} {musuji}");
    }

    [Fact]
    public async Task Lv3同士で半荘を回しても例外なく終わる()
    {
        var factory = new AgentFactory();
        for (int g = 0; g < 5; g++)
        {
            var agents = Enumerable.Range(0, 4).Select(_ => factory.Create(AiLevel.Defensive)).ToArray();
            var result = await new GameEngine(agents, seed: 300 + g).PlayAsync();
            Assert.Equal(100000, result.FinalScores.Sum());
        }
    }
}

public class DefensiveMatchTests
{
    private sealed class Observer(Action<GameEvent> handler) : IGameObserver { public void OnEvent(GameEvent e) => handler(e); }

    /// <summary>Lv2 3 人の卓で、席を回しながら放銃率を比べる(乱数固定なので毎回同じ結果になる)。</summary>
    private static async Task<double> DealInRate(AiLevel level)
    {
        var factory = new AgentFactory();
        int rounds = 0, dealIns = 0;
        for (int g = 0; g < 60; g++)
        {
            int seat = g % 4;
            var agents = Enumerable.Range(0, 4).Select(i => factory.Create(i == seat ? level : AiLevel.Efficiency)).ToArray();
            var engine = new GameEngine(agents, seed: 700 + g);
            engine.AddObserver(new Observer(e =>
            {
                if (e is not RoundEnded r) return;
                rounds++;
                if (r.Result.Wins.Any(w => w.Loser == seat)) dealIns++;
            }), seat);
            await engine.PlayAsync();
        }
        return (double)dealIns / rounds;
    }

    [Fact]
    public async Task Lv3はLv2より放銃が少ない()
    {
        double lv2 = await DealInRate(AiLevel.Efficiency);
        double lv3 = await DealInRate(AiLevel.Defensive);
        Assert.True(lv3 < lv2, $"放銃率 Lv2 {lv2:P1} / Lv3 {lv3:P1}");
    }
}
