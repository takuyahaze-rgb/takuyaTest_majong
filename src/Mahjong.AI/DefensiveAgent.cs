using Mahjong.Core;

namespace Mahjong.AI;

/// <summary>
/// Lv3: 押し引き。普段は Lv2(牌効率)と同じに打ち、他家がリーチしたら守りを考える。
/// <list type="bullet">
/// <item>打牌後も聴牌なら押す(牌効率どおり。リーチもする)</item>
/// <item>一向聴なら、向聴数を落とさない打牌の中で最も安全な牌を切る。ただしそれが無筋の数牌など危ない牌しかなければオリる</item>
/// <item>二向聴以上ならオリる(向聴数は気にせず最も安全な牌を切る)。聴牌していなければ鳴きもしない</item>
/// </list>
/// 安全度は 現物(リーチ後に見逃された牌を含む) > 字牌の枚数・筋 > 端の牌 > 真ん中の牌 の順(<see cref="Danger"/>)。
/// Lv2 3 人と 800 半荘打たせた結果、放銃率 17.2% → 11.0%、平均順位 2.475 → 2.386 だった(既定の設定)。
/// </summary>
/// <param name="foldShanten">打牌後の向聴数がこれ以上ならオリる。</param>
/// <param name="pushLimit">オリない向聴数のとき、前に進むために切ってよい危険度の上限(リーチ者 1 人あたり)。</param>
public sealed class DefensiveAgent(int foldShanten = 2, int pushLimit = DefensiveAgent.DefaultPushLimit) : EfficiencyAgent
{
    /// <summary>危険度の上限の既定値。片筋(10)や無筋(11〜14)は切らず、字牌(〜8)や端の牌(9)までは切る。</summary>
    public const int DefaultPushLimit = 9;

    public override Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions o)
    {
        var threats = Threats(view);
        if (o.CanTsumo || view.IsRiichi || threats.Count == 0 || AiUtil.ShouldKita(view, o)) return base.ChooseTurnActionAsync(view, o);

        var counts = view.ClosedCounts();
        int melds = view.Melds.Count;
        var best = ChooseDiscard(view, o.Discards, counts, melds);

        // 打牌後も聴牌なら押す
        if (best.Shanten <= 0) return base.ChooseTurnActionAsync(view, o);

        var unseen = AiUtil.UnseenCounts(view);
        var all = o.Discards.OrderBy(t => t.IsRed).GroupBy(t => t.Kind).Select(g => g.First()).ToList();
        var safe = threats.ToDictionary(p => p.Seat, p => SafeKinds(view, p));
        int DangerOf(Tile t) => threats.Sum(p => Danger(t.Kind, p, unseen, safe[p.Seat]));
        Tile Safest(IEnumerable<Tile> tiles) => tiles
            .OrderBy(DangerOf)
            .ThenBy(t => t.Kind == best.Tile.Kind ? 0 : 1)   // 同じ安全度なら牌効率の良い方
            .First();

        // 一向聴: 向聴数を落とさない牌の中に、無筋より安全な牌があれば前に進む。なければオリる
        if (best.Shanten < foldShanten)
        {
            var keep = all.Where(t =>
            {
                counts[t.Kind]--;
                int s = Shanten.Calculate(counts, melds);
                counts[t.Kind]++;
                return s <= best.Shanten;
            }).ToList();
            var forward = Safest(keep);
            if (DangerOf(forward) <= pushLimit * threats.Count) return Task.FromResult(TurnAction.Discard(forward));
        }

        // オリ: 向聴数は気にせず、最も安全な牌を切る
        return Task.FromResult(TurnAction.Discard(Safest(all)));
    }

    public override Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions o)
    {
        if (o.CanRon) return Task.FromResult(CallDecision.Ron);

        // リーチ者がいて聴牌していなければ、鳴いて手を短くしない
        if (Threats(view).Count > 0 && Shanten.Calculate(view.ClosedCounts(), view.Melds.Count) > 0)
            return Task.FromResult(CallDecision.Pass);

        return base.ChooseCallAsync(view, o);
    }

    /// <summary>
    /// リーチ者 <paramref name="threat"/> にロンされない牌種:
    /// リーチ者の河の牌と、リーチの後に誰かが捨てて見逃された牌(リーチ後の見逃しはフリテンになる)。
    /// 河には全員共通の時刻が無いので、打牌は席順に回るものとして「リーチ宣言牌より後」を河の位置で見積もる。
    /// </summary>
    public static HashSet<int> SafeKinds(PlayerView view, PublicPlayerInfo threat)
    {
        var safe = threat.River.Select(d => d.Tile.Kind).ToHashSet();
        int riichiIndex = -1;
        for (int i = 0; i < threat.River.Count; i++)
            if (threat.River[i].IsRiichiTile) riichiIndex = i;
        if (riichiIndex < 0) return safe;

        // 各巡目は親から順に打つ。親から見てリーチ者より後の席は同じ巡目の打牌から、前の席は次の巡目からがリーチ後
        int n = view.Players.Count;   // 3 人打ちは 3
        int Order(int seat) => (seat - view.Dealer + n) % n;
        foreach (var p in view.Players)
        {
            if (p.Seat == threat.Seat) continue;
            int start = Order(p.Seat) > Order(threat.Seat) ? riichiIndex : riichiIndex + 1;
            for (int i = start; i < p.River.Count; i++) safe.Add(p.River[i].Tile.Kind);
        }
        return safe;
    }

    /// <summary>リーチしている他家。</summary>
    private static List<PublicPlayerInfo> Threats(PlayerView view) =>
        view.Players.Where(p => p.Seat != view.Seat && p.IsRiichi).ToList();

    /// <summary>
    /// リーチ者 <paramref name="threat"/> に対する、その牌種の危険度(0 が安全、大きいほど危険)。
    /// </summary>
    /// <param name="unseen">自分から見えていない残り枚数(<see cref="AiUtil.UnseenCounts"/>)。</param>
    /// <param name="safeKinds">リーチ者にロンされない牌種(<see cref="SafeKinds"/>)。省略時はリーチ者の河だけで判断する。</param>
    public static int Danger(int kind, PublicPlayerInfo threat, int[] unseen, ISet<int>? safeKinds = null)
    {
        // 現物: リーチ者の河にある牌は、その人にはロンされない(フリテン)
        if (safeKinds?.Contains(kind) == true || threat.River.Any(d => d.Tile.Kind == kind)) return 0;

        if (TileKinds.IsHonor(kind))
        {
            // 字牌は見えていない枚数が少ないほど安全(残り 1 枚なら単騎、0 枚なら国士しかない)
            return unseen[kind] switch { 0 => 1, 1 => 3, 2 => 6, _ => 8 };
        }

        int n = TileKinds.NumberOf(kind);
        bool InRiver(int number) => number is >= 1 and <= 9 && threat.River.Any(d => d.Tile.Kind == kind - n + number);

        // 筋: 両面待ちを否定できるか(1・9 は 4・6、2・8 は 5、3・7 は 6・4 で、4〜6 は両側が要る)
        bool lowSide = n <= 3 || InRiver(n - 3);
        bool highSide = n >= 7 || InRiver(n + 3);
        int baseDanger = n switch { 1 or 9 => 9, 2 or 8 => 11, 3 or 7 => 12, _ => 14 };

        if (lowSide && highSide)
            return n is 1 or 9 ? 3 : 4;      // 筋(両面には当たらない。嵌張・単騎・シャンポンは残る)
        if (n is >= 4 and <= 6 && (InRiver(n - 3) || InRiver(n + 3)))
            return 10;                        // 片筋
        return baseDanger;
    }
}
