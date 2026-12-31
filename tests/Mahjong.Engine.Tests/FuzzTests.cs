using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Engine.Tests;

/// <summary>
/// 合法手の中から乱数で選ぶエージェントで大量に対局し、例外が出ないこと・点数の合計が保たれることを確かめる
/// (槓・北抜き・鳴き・九種九牌などのめったに通らない分岐も通す)。
/// </summary>
public class FuzzTests
{
    private sealed class RandomLegalAgent(int seed) : IPlayerAgent
    {
        private readonly Random _r = new(seed);

        public Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions o)
        {
            var actions = new List<TurnAction>();
            if (o.CanTsumo && _r.Next(4) > 0) return Task.FromResult(TurnAction.Tsumo());
            if (o.CanKita && _r.Next(3) > 0) actions.Add(TurnAction.Kita());
            foreach (int k in o.AnkanKinds) if (_r.Next(2) == 0) actions.Add(TurnAction.Ankan(k));
            foreach (int k in o.KakanKinds) if (_r.Next(2) == 0) actions.Add(TurnAction.Kakan(k));
            if (o.CanKyuushu && _r.Next(10) == 0) actions.Add(TurnAction.Kyuushu());
            if (o.CanRiichi && _r.Next(2) == 0)
            {
                var r = o.Discards.Where(t => o.RiichiDiscards.Any(x => x.Kind == t.Kind)).ToList();
                if (r.Count > 0) actions.Add(TurnAction.Discard(r[_r.Next(r.Count)], riichi: true));
            }
            if (actions.Count > 0 && _r.Next(3) > 0) return Task.FromResult(actions[_r.Next(actions.Count)]);
            return Task.FromResult(TurnAction.Discard(o.Discards[_r.Next(o.Discards.Count)]));
        }

        public Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions o)
        {
            if (o.CanRon && _r.Next(4) > 0) return Task.FromResult(CallDecision.Ron);
            var calls = new List<CallDecision> { CallDecision.Pass };
            if (o.CanPon) calls.Add(CallDecision.Pon());
            if (o.CanDaiminkan) calls.Add(CallDecision.Daiminkan());
            foreach (var c in o.ChiCandidates) calls.Add(CallDecision.Chi(c));
            return Task.FromResult(calls[_r.Next(calls.Count)]);
        }
    }

    /// <summary>局の途中の状態が正しいかを毎回確かめる観測者。</summary>
    private sealed class Checker(GameState state, int total) : IGameObserver
    {
        public int Kitas { get; private set; }
        public int Kans { get; private set; }
        private int _sticks;

        public void OnEvent(GameEvent e)
        {
            // 鳴いた牌(画面で横に倒す牌)が副露の中にある。暗槓には無く、加槓は足した牌も持つ
            if (e is MeldDeclared md)
            {
                var m = md.Meld;
                if (m.Type == MeldType.Ankan) Assert.Null(m.CalledTile);
                else Assert.True(m.CalledTile is Tile c && m.Tiles.Contains(c), "鳴いた牌が副露に無い");
                if (m.Type == MeldType.Kakan) Assert.True(m.AddedTile is Tile a && m.Tiles.Contains(a) && a != m.CalledTile, "加槓で足した牌が無い");
                else Assert.Null(m.AddedTile);
            }
            switch (e)
            {
                case RoundStarted r:
                    Assert.Equal(total, r.Scores.Sum() + r.RiichiSticks * 1000);
                    _sticks = r.RiichiSticks;
                    break;
                case RiichiAccepted:
                    _sticks++;
                    break;
                case KitaDeclared k:
                    Kitas++;
                    Assert.Equal(TileKind.North, (TileKind)k.Tile.Kind);
                    Assert.Equal(3, state.Players.Length);
                    break;
                case MeldDeclared { Meld.Type: MeldType.Ankan or MeldType.Kakan or MeldType.Daiminkan }:
                    Kans++;
                    break;
                case TileDiscarded d:
                    var p = state.Players[d.Seat];
                    Assert.Equal(13 - p.Hand.Melds.Count * 3, p.Hand.Closed.Count);
                    break;
                case RoundEnded end:
                    // 点の移動の合計は、和了なら受け取った供託の分、流局なら 0
                    bool win = end.Result.Type is RoundEndType.Tsumo or RoundEndType.Ron;
                    Assert.Equal(win ? _sticks * 1000 : 0, end.Result.ScoreDeltas.Sum());
                    Assert.Equal(state.Players.Length, end.Result.ScoreDeltas.Count);
                    foreach (var w in end.Result.Wins)
                    {
                        var sc = w.Score;
                        Assert.True(sc.IsValid);
                        if (!sc.IsYakuman)
                        {
                            Assert.True(sc.Han >= 1, $"翻が {sc.Han}");
                            Assert.True(sc.Fu == 25 || (sc.Fu >= 20 && sc.Fu % 10 == 0), $"符が {sc.Fu}");
                        }
                        if (w.Loser is not null) Assert.True(sc.RonPayment >= 1000, $"ロンの点が {sc.RonPayment}");
                    }
                    // 牌の枚数: 場に出た牌(手牌・副露・鳴かれていない河・抜いた北)は、牌山の全枚数 − 王牌 − ツモれる残り と同じで、重複しない
                    var inPlay = state.Players.SelectMany(x => x.Hand.Closed
                        .Concat(x.Hand.Melds.SelectMany(m => m.Tiles))
                        .Concat(x.River.Discards.Where(d => !d.IsCalled).Select(d => d.Tile))
                        .Concat(x.Kita)).ToList();
                    Assert.Equal(state.Wall.Total - Wall.DeadWallSize - state.Wall.Remaining, inPlay.Count);
                    Assert.Equal(inPlay.Count, inPlay.Select(t => t.Id).Distinct().Count());
                    break;
            }
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(3)]
    public async Task 乱数で合法手を選んで何局打っても壊れない(int players)
    {
        int kitas = 0, kans = 0;
        var rules = players == 3 ? RuleSet.Sanma : RuleSet.Default;
        int total = rules.StartingPoints * players;
        for (int seed = 1; seed <= 150; seed++)
        {
            var agents = Enumerable.Range(0, players).Select(i => (IPlayerAgent)new RandomLegalAgent(seed * 10 + i)).ToArray();
            var game = new GameEngine(agents, seed, rules with { Length = GameLength.Tonpuu });
            var checker = new Checker(game.State, total);
            game.AddObserver(checker);
            var result = await game.PlayAsync();
            Assert.Equal(total, result.FinalScores.Sum());
            kitas += checker.Kitas;
            kans += checker.Kans;
        }
        Assert.True(kans > 0, "槓が一度も出ませんでした");
        if (players == 3) Assert.True(kitas > 0, "北抜きが一度も出ませんでした");
    }
}
