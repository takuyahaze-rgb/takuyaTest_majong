using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Online;

/// <summary>
/// 席の番号を、ある席が 0(手前)になるように回す。
/// ブラウザの対局画面は「自分は席 0」として作ってあるので、サーバーは人ごとに回してから送る。
/// 送る前に、通信に要らない和了形の分解(ScoreResult.Decomposition)も外す。
/// </summary>
/// <param name="playerCount">人数(3 人打ちは 3)。</param>
public readonly struct SeatRotation(int mySeat, int playerCount = 4)
{
    /// <summary>実際の席 → 受け取る人から見た席。</summary>
    public int Rel(int seat) => (seat - mySeat + playerCount) % playerCount;

    /// <summary>受け取る人から見た席 → 実際の席。</summary>
    public int Abs(int relSeat) => (relSeat + mySeat) % playerCount;

    /// <summary>席順の並び(席 0〜3。3 人打ちは 0〜2)を、受け取る人から見た順に並べ替える。</summary>
    public IReadOnlyList<T> List<T>(IReadOnlyList<T> bySeat)
    {
        var self = this;
        return bySeat.Count == playerCount ? Enumerable.Range(0, playerCount).Select(rel => bySeat[self.Abs(rel)]).ToArray() : bySeat;
    }

    public Meld Meld(Meld m) => m with { FromSeat = Rel(m.FromSeat) };

    public PlayerView View(PlayerView v)
    {
        var self = this;
        return v with
        {
            Seat = Rel(v.Seat),
            Melds = v.Melds.Select(Meld).ToArray(),
            Players = List(v.Players).Select(p => p with { Seat = self.Rel(p.Seat), Melds = p.Melds.Select(self.Meld).ToArray() }).ToArray(),
            Dealer = Rel(v.Dealer),
        };
    }

    public TurnOptions Turn(TurnOptions o) => o with { TsumoScore = Strip(o.TsumoScore) };

    public CallOptions Call(CallOptions o) => o with { FromSeat = Rel(o.FromSeat), RonScore = Strip(o.RonScore) };

    public RoundResult Result(RoundResult r)
    {
        var self = this;
        return r with
        {
            Wins = r.Wins.Select(w => w with
            {
                Winner = self.Rel(w.Winner),
                Loser = w.Loser is int l ? self.Rel(l) : null,
                Score = Strip(w.Score)!,
            }).ToArray(),
            ScoreDeltas = List(r.ScoreDeltas),
            TenpaiSeats = r.TenpaiSeats.Select(Rel).Order().ToArray(),
            NagashiManganSeats = r.NagashiManganSeats.Select(Rel).Order().ToArray(),
            FinalHands = List(r.FinalHands),
        };
    }

    public GameResult Game(GameResult g) => g with
    {
        FinalScores = List(g.FinalScores),
        Ranking = g.Ranking.Select(Rel).ToArray(),
    };

    private static ScoreResult? Strip(ScoreResult? s) => s is null ? null : s with { Decomposition = null };
}
