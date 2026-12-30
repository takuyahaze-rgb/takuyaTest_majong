using Mahjong.Core;

namespace Mahjong.Engine;

/// <summary>
/// 半荘(または東風戦)の進行。局を繰り返し、親・本場・供託を管理する。
/// 席 0 を起家とする。
/// </summary>
public sealed class GameEngine
{
    private readonly IReadOnlyList<IPlayerAgent> _agents;
    private readonly ScoreCalculator _calc;
    private readonly int _seed;

    public GameEngine(IReadOnlyList<IPlayerAgent> agents, int seed, RuleSet? rules = null, ScoreCalculator? calculator = null)
    {
        State = new GameState(rules ?? RuleSet.Default);
        if (agents.Count != State.PlayerCount) throw new ArgumentException($"エージェントは {State.PlayerCount} 人分必要です。");
        _agents = agents;
        _seed = seed;
        _calc = calculator ?? ScoreCalculator.CreateDefault();
    }

    public GameState State { get; }

    public EventHub Events { get; } = new();

    /// <param name="seat">その席の視点で見る(null なら全員の牌が見える)。</param>
    public void AddObserver(IGameObserver observer, int? seat = null) => Events.Add(observer, seat);

    public async Task<GameResult> PlayAsync()
    {
        var s = State;
        var random = new Random(_seed);   // 局ごとの牌山のシードを作る(同じシードなら半荘全体を再現できる)
        int n = s.PlayerCount;   // 3 人打ちは 1 場 3 局
        int lastRoundIndex = (s.Rules.Length == GameLength.Tonpuu ? 1 : 2) * n - 1;
        int roundIndex = 0;   // 0 = 東1局, n = 南1局
        int roundsPlayed = 0;

        Events.Publish(new GameStarted(s.Players.Select(p => p.Score).ToList()));

        while (true)
        {
            s.RoundWind = (TileKind)(27 + roundIndex / n);
            s.RoundNumber = roundIndex % n + 1;
            s.Dealer = roundIndex % n;
            s.Wall = new Wall(random.Next(), s.Rules);

            var result = await new RoundEngine(s, _agents, _calc, Events).PlayAsync();
            roundsPlayed++;

            // 誰かの持ち点がマイナスになったら終了(トビ)
            if (s.Players.Any(p => p.Score < 0)) break;

            // アガリやめ: 最後の局で親が和了して 1 位なら、連荘せずに終わる(雀魂と同じ。聴牌での連荘は続ける)
            bool dealerWon = result.Wins.Any(w => w.Winner == s.Dealer);
            if (roundIndex == lastRoundIndex && dealerWon && IsTop(s, s.Dealer)) break;

            bool childWon = result.Type is RoundEndType.Tsumo or RoundEndType.Ron && !result.DealerContinues;
            s.Honba = childWon ? 0 : s.Honba + 1;
            if (!result.DealerContinues) roundIndex++;
            if (roundIndex > lastRoundIndex) break;
        }

        // 残った供託は 1 位が受け取る
        var ranking = Ranking(s);
        s.Players[ranking[0]].Score += s.RiichiSticks * 1000;
        s.RiichiSticks = 0;

        var gameResult = new GameResult(s.Players.Select(p => p.Score).ToList(), ranking, roundsPlayed);
        Events.Publish(new GameEnded(gameResult));
        return gameResult;
    }

    /// <summary>順位(点数の高い順。同点なら起家に近い席が上)。</summary>
    private static List<int> Ranking(GameState s) =>
        Enumerable.Range(0, s.PlayerCount).OrderByDescending(i => s.Players[i].Score).ThenBy(i => i).ToList();

    private static bool IsTop(GameState s, int seat) => Ranking(s)[0] == seat;
}
