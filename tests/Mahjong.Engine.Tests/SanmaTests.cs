using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Engine.Tests;

/// <summary>3 人打ち(雀魂準拠)のルールを確かめるテスト。席 0 が親。</summary>
public class SanmaTests
{
    private static async Task<(RoundResult Result, GameState State, EventLog Log)> Play(Wall wall, IPlayerAgent[] agents)
    {
        var state = new GameState(RuleSet.Sanma) { Wall = wall, Dealer = 0 };
        var hub = new EventHub();
        var log = new EventLog();
        hub.Add(log);
        var result = await new RoundEngine(state, agents, hub: hub).PlayAsync();
        return (result, state, log);
    }

    /// <summary>北を抜けるときは抜き、あとは貪欲に打つエージェント(シミュレーション用)。</summary>
    private sealed class KitaGreedyAgent : IPlayerAgent
    {
        private readonly GreedyAgent _greedy = new();

        public Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions o) =>
            !o.CanTsumo && o.CanKita ? Task.FromResult(TurnAction.Kita()) : _greedy.ChooseTurnActionAsync(view, o);

        public Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions o) => _greedy.ChooseCallAsync(view, o);
    }

    [Fact]
    public void 牌山は萬子の2から8を抜いた108枚で赤は5pと5s()
    {
        var wall = new Wall(1, RuleSet.Sanma);
        Assert.True(wall.IsSanma);
        Assert.Equal(108, wall.AllTiles.Count);
        Assert.DoesNotContain(wall.AllTiles, t => t.Kind is >= 1 and <= 7);
        Assert.Equal(["5p", "5s"], wall.AllTiles.Where(t => t.IsRed).Select(t => TileKinds.ToDisplay(t.Kind)).Order());
        Assert.Equal(108 - 14, wall.Remaining);
        Assert.Equal(8, wall.RinshanRemaining);
    }

    [Fact]
    public void ドラ表示牌が1mならドラは9m_9mなら1m()
    {
        Assert.Equal(8, TileKinds.DoraFromIndicator(0, sanma: true));
        Assert.Equal(0, TileKinds.DoraFromIndicator(8, sanma: true));
        Assert.Equal(1, TileKinds.DoraFromIndicator(0, sanma: false));
    }

    [Fact]
    public void ツモ損で北家の分は払われず_本場はロン300点()
    {
        // 子の満貫ツモ: 親 4000・子 2000 の 2 人分で 6000 点(4 人打ちなら 8000 点)
        var tsumo = ScoreTable.From(5, 30, isTsumo: true, isDealer: false, playerCount: 3);
        Assert.Equal(6000, tsumo.Payment);
        // 1 本場のロン: 300 点加算(雀魂と同じ)。ツモは 1 人 100 点
        Assert.Equal(8000 + 300, ScoreTable.From(5, 30, isTsumo: false, isDealer: false, honba: 1, playerCount: 3).RonPayment);
        Assert.Equal(4000 + 100, ScoreTable.From(5, 30, isTsumo: true, isDealer: true, honba: 1, playerCount: 3).TsumoPaymentFromNonDealer);
    }

    [Fact]
    public async Task 北を抜くと嶺上牌をツモり_抜きドラが1翻つく()
    {
        // 親: 123p456p789s 11s 5s 北 → 5s をツモって北を抜き、嶺上牌の 1s で和了(門前清自摸和・嶺上開花・抜きドラ)
        var wall = WallBuilder.Build(["123p456p789s115s4z", null, null], draws: "5s", doraIndicator: "6z", rinshan: "1s");
        var dealer = new ScriptedAgent(turn: (_, o) => !o.CanTsumo && o.CanKita ? TurnAction.Kita() : null);
        var (r, state, log) = await Play(wall, [dealer, new TsumogiriAgent(false), new TsumogiriAgent(false)]);

        Assert.Equal(RoundEndType.Tsumo, r.Type);
        var yaku = r.Wins[0].Score.Yaku.Select(y => y.Name).ToList();
        Assert.Contains("嶺上開花", yaku);
        Assert.Contains("抜きドラ", yaku);
        Assert.DoesNotContain("天和", yaku);
        Assert.Contains(log.Events, e => e is KitaDeclared { Seat: 0 });
        Assert.Single(state.Players[0].Kita);
        // 親の 30符3翻ツモは 2000 オール。北家がいないので 2 人分
        Assert.Equal([4000, -2000, -2000], r.ScoreDeltas);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ほかの人が北を抜くとリーチした人の一発も消える(bool kita)
    {
        // 親: 123p456p789s 11s 5s 西 に 6s をツモって西切りリーチ(4s・7s 待ち)。席1 が北を抜くかどうかを変え、
        // 親が次のツモの 7s で和了したときに一発が付くかを見る(雀魂と同じく、北抜きは全員の一発を消す)
        var wall = WallBuilder.Build(["123p456p789s115s3z", "19m258p369s12334z", "19m258p369s12366z"], draws: "6s1p2p7s", doraIndicator: "6z", rinshan: "9p");
        var dealer = new ScriptedAgent(turn: (_, o) =>
            o.CanTsumo ? TurnAction.Tsumo()
            : o.RiichiDiscards.FirstOrDefault(t => t.Kind == (int)TileKind.West) is { Kind: (int)TileKind.West } west ? TurnAction.Discard(west, riichi: true)
            : null);
        var other = new ScriptedAgent(turn: (_, o) => kita && o.CanKita ? TurnAction.Kita() : null);
        var (r, _, log) = await Play(wall, [dealer, other, new TsumogiriAgent(false)]);

        Assert.Equal(RoundEndType.Tsumo, r.Type);
        Assert.Equal(0, r.Wins[0].Winner);
        Assert.Equal(kita, log.Events.Any(e => e is KitaDeclared { Seat: 1 }));
        Assert.Equal(!kita, r.Wins[0].Score.Yaku.Any(y => y.Name == "一発"));
    }

    [Fact]
    public async Task リーチの一発目に抜かれた北をロンすると一発が付く()
    {
        // 席1 は 白の暗刻を持った北の単騎待ちで 9p を切ってリーチ。親が次のツモの北を抜いたところを席1 がロン
        // (北抜きはロンされなかったときに成立するので、一発は消えない)
        var wall = WallBuilder.Build(["19m258p369s12366z", "555z123p456p789s4z", null], draws: "1p9p2p4z", doraIndicator: "6z");
        var dealer = new ScriptedAgent(turn: (_, o) => o.CanKita ? TurnAction.Kita() : null);
        var seat1 = new ScriptedAgent(turn: (_, o) => o.CanRiichi && o.DrawnTile is { Kind: (int)TileKind.P9 } d ? TurnAction.Discard(d, riichi: true) : null);
        var (r, _, log) = await Play(wall, [dealer, seat1, new TsumogiriAgent(false)]);

        Assert.Contains(log.Events, e => e is RiichiAccepted { Seat: 1 });
        Assert.Contains(log.Events, e => e is KitaDeclared { Seat: 0 });
        Assert.Equal(RoundEndType.Ron, r.Type);
        Assert.Equal((1, (int?)0), (r.Wins[0].Winner, r.Wins[0].Loser));
        Assert.Contains("一発", r.Wins[0].Score.Yaku.Select(y => y.Name));
    }

    [Fact]
    public async Task 抜いた北でロンできる_槍槓は付かない()
    {
        // 席1 は 白の暗刻を持った北の単騎待ち。親が北を抜いたところをロン(白のみ 40符1翻 1300点)
        var wall = WallBuilder.Build(["19m258p369s12344z", "555z123p456p789s4z", "19m258p369s12366z"], doraIndicator: "6z");
        CallOptions? seen = null;
        var dealer = new ScriptedAgent(turn: (_, o) => o.CanKita ? TurnAction.Kita() : null);
        var robber = new ScriptedAgent(call: (_, o) => { seen = o; return o.CanRon ? CallDecision.Ron : null; });
        var (r, _, _) = await Play(wall, [dealer, robber, new TsumogiriAgent(false)]);

        Assert.True(seen!.IsKita);
        Assert.False(seen.IsChankan);
        Assert.False(seen.CanPon);
        Assert.Equal(RoundEndType.Ron, r.Type);
        Assert.Equal((1, (int?)0), (r.Wins[0].Winner, r.Wins[0].Loser));
        Assert.DoesNotContain("槍槓", r.Wins[0].Score.Yaku.Select(y => y.Name));
        Assert.Equal([-1300, 1300, 0], r.ScoreDeltas);
    }

    [Fact]
    public async Task 流局の不聴罰符は場に2000点()
    {
        var noten = "19m258p369s12355z";
        var wall = WallBuilder.Build([noten, "234p567p789s1155s", noten]);
        var (r, _, _) = await Play(wall, [new TsumogiriAgent(false), new TsumogiriAgent(false), new TsumogiriAgent(false)]);

        Assert.Equal(RoundEndType.ExhaustiveDraw, r.Type);
        Assert.Equal([1], r.TenpaiSeats);
        Assert.Equal([-1000, 2000, -1000], r.ScoreDeltas);
    }

    [Fact]
    public async Task チーはできない()
    {
        // 席1 は 1123p を持っていて、親の 1p を下家で受ける。ポンは選べるがチーは出ない
        var wall = WallBuilder.Build(["19m258p369s12355z", "19m1123p369s1235z", null], draws: "1p");
        var asked = new List<CallOptions>();
        var seat1 = new ScriptedAgent(call: (_, o) => { asked.Add(o); return null; });
        var (_, _, _) = await Play(wall, [new TsumogiriAgent(false), seat1, new TsumogiriAgent(false)]);
        Assert.Contains(asked, o => o.CanPon && o.Tile.Kind == 9);
        Assert.All(asked, o => Assert.False(o.CanChi));
    }

    [Fact]
    public async Task 三人打ちの半荘を何度回しても点数の合計は105000点()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var log = new EventLog();
            var game = new GameEngine(Enumerable.Range(0, 3).Select(_ => (IPlayerAgent)new KitaGreedyAgent()).ToArray(), seed, RuleSet.Sanma);
            game.AddObserver(log);
            var result = await game.PlayAsync();

            Assert.Equal(105000, result.FinalScores.Sum());
            Assert.Equal(3, result.Ranking.Distinct().Count());
            foreach (var e in log.Events.OfType<RoundStarted>())
            {
                Assert.Equal(105000, e.Scores.Sum() + e.RiichiSticks * 1000);
                Assert.InRange(e.RoundNumber, 1, 3);
                Assert.InRange(e.Dealer, 0, 2);
            }
        }
    }

    [Fact]
    public async Task 三人打ちの東風戦は東3局までに終わる()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            var log = new EventLog();
            var rules = RuleSet.Sanma with { Length = GameLength.Tonpuu };
            var game = new GameEngine(Enumerable.Range(0, 3).Select(_ => (IPlayerAgent)new KitaGreedyAgent()).ToArray(), seed, rules);
            game.AddObserver(log);
            await game.PlayAsync();
            Assert.All(log.Events.OfType<RoundStarted>(), e => Assert.Equal(TileKind.East, e.RoundWind));
        }
    }
}
