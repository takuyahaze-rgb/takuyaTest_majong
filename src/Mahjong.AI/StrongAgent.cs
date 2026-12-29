using Mahjong.Core;

namespace Mahjong.AI;

/// <summary>
/// Lv4(攻守バランス)と Lv5(最強)。Lv3(押し引き)と同じ考え方をもとに、自動対戦で効き目を確かめた工夫を足した AI。
/// <list type="bullet">
/// <item>打点: ドラ・赤ドラ・役牌の対子を、受け入れ 3 枚分の価値として残す</item>
/// <item>守り: 聴牌を保つ打牌が複数あれば、リーチ者に安全な方を選ぶ。壁(ノーチャンス)の牌を筋と同じくらい安全とみなす。3 つ鳴いている他家にも危ない牌を控える</item>
/// <item>鳴き: 三向聴以上からは役牌のポン以外は鳴かない</item>
/// <item>Lv5 だけ: 一向聴で 1 手先まで読み、良い形の聴牌になる打牌を選ぶ。局の終わり(山の残り 12 枚以下)は、役が無くても聴牌になる鳴きをして流局の聴牌料を取りにいく</item>
/// </list>
/// 何も指定しない <see cref="Options"/> は Lv3 と同じ打ち方になる(工夫を 1 つずつ足して比べるため)。
/// Lv3 2 人と東南戦 8000 回打たせた平均順位: Lv3 同士 2.500、Lv4 2.480、Lv5 2.474。
/// 試して弱くなったもの(喰いタン・混一色の鳴き、役牌の対子を持つときの鳴き、押す危険度の上限を上げる)は既定で使わない。
/// </summary>
public sealed class StrongAgent(StrongAgent.Options options) : IPlayerAgent
{
    /// <summary>強さの調整(自動対戦で比べて決める)。</summary>
    public sealed record Options
    {
        /// <summary>一向聴で 1 手先まで読む。</summary>
        public bool Lookahead { get; init; }
        /// <summary>ドラ・赤ドラ・役牌の対子を残す強さ(受け入れ何枚分か。0 で考えない)。</summary>
        public double ValueWeight { get; init; }
        /// <summary>3 つ鳴いている他家も攻撃とみなして守る。</summary>
        public bool DefendOpenHands { get; init; }
        /// <summary>喰いタン・混一色の鳴きもする。</summary>
        public bool ExpandedCalls { get; init; }
        /// <summary>混一色の鳴きもする(ExpandedCalls のとき)。</summary>
        public bool HonitsuCalls { get; init; } = true;
        /// <summary>聴牌でも、待ちが少なく危ない牌しかなければオリる。</summary>
        public bool TenpaiFold { get; init; }
        /// <summary>一向聴でオリずに前に進む危険度の上限(リーチ者 1 人あたり)。</summary>
        public int PushLimit { get; init; } = 9;
        /// <summary>この向聴数以上(打牌後)なら、リーチ者に対してオリる。</summary>
        public int FoldShanten { get; init; } = 2;
        /// <summary>役牌の対子を持っていれば、ほかの鳴きもする(あとで役牌を重ねる見込み)。</summary>
        public bool YakuhaiPairCalls { get; init; }
        /// <summary>門前の一向聴からは、聴牌になる鳴きだけする。</summary>
        public bool MenzenCallLimit { get; init; }
        /// <summary>三向聴以上からは、役牌のポン以外の鳴きをしない。</summary>
        public bool FarCallLimit { get; init; }
        /// <summary>リーチ者がいて聴牌を保てるとき、より安全な聴牌打牌を選ぶ。</summary>
        public bool SaferTenpai { get; init; }
        /// <summary>リーチ者がいるときは槓しない。</summary>
        public bool NoKanVsRiichi { get; init; }
        /// <summary>待ちが残っていない(空聴)ならリーチしない。</summary>
        public bool KaratenCheck { get; init; }
        /// <summary>手が高い(ドラ・赤ドラ・役牌)ほど、一向聴で押す危険度の上限を上げる(打点 1 つあたり)。</summary>
        public int ValuePush { get; init; }
        /// <summary>壁(ノーチャンス): 隣の牌が 4 枚見えていて両面待ちがありえない牌を、筋と同じくらい安全とみなす。</summary>
        public bool Kabe { get; init; }
        /// <summary>局の終わりごろ(山の残りがこれ以下)は、役が無くても聴牌になる鳴きをする(流局の聴牌料のため。0 でしない)。</summary>
        public int LateTenpaiWall { get; init; }
    }

    /// <summary>Lv4(攻守バランス)の設定。</summary>
    public static Options Balanced { get; } = new()
    {
        ValueWeight = 3, SaferTenpai = true, FarCallLimit = true, Kabe = true, DefendOpenHands = true,
    };

    /// <summary>Lv5(最強)の設定。AI サポートとオートもこれを使う。</summary>
    public static Options Strongest { get; } = Balanced with { Lookahead = true, LateTenpaiWall = 12 };

    private readonly bool lookahead = options.Lookahead;

    /// <summary>このくらい危ない牌(片筋・無筋)は、待ちが少ない聴牌なら切らない。</summary>
    private const int DangerousTile = 11;

    public bool Lookahead => lookahead;

    /// <summary>1 手先まで読む打牌の数。</summary>
    private const int LookaheadWidth = 5;

    // ───── 自分の番 ─────

    public Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions o) => Task.FromResult(ChooseTurn(view, o));

    private TurnAction ChooseTurn(PlayerView view, TurnOptions o)
    {
        if (o.CanTsumo) return TurnAction.Tsumo();
        if (AiUtil.ShouldKita(view, o)) return TurnAction.Kita();

        var counts = view.ClosedCounts();
        int melds = view.Melds.Count;

        // 九種九牌: 国士無双が遠ければ流す
        if (o.CanKyuushu && Shanten.Kokushi(counts) > 3) return TurnAction.Kyuushu();

        // リーチ中: 待ちが変わらない暗槓だけはして(エンジンが許したものだけ来る)、あとはツモ切り
        if (view.IsRiichi)
        {
            if (o.AnkanKinds.Count > 0) return TurnAction.Ankan(o.AnkanKinds[0]);
            var drawn = o.DrawnTile is Tile d && o.Discards.Any(t => t.Id == d.Id) ? d : o.Discards[^1];
            return TurnAction.Discard(drawn);
        }

        var unseen = AiUtil.UnseenCounts(view);
        var candidates = Evaluate(view, o.Discards, counts, melds, unseen);
        var best = candidates[0];
        var threats = Threats(view, options.DefendOpenHands);
        bool riichiThreat = threats.Any(t => t.IsRiichi);

        // 槓: 向聴数が悪くならず、リーチ者がいない(新しいドラを相手に乗せない)ときだけ
        if (!riichiThreat || !options.NoKanVsRiichi)
        {
            foreach (int k in o.AnkanKinds)
            {
                counts[k] -= 4;
                int s = Shanten.Calculate(counts, melds + 1);
                counts[k] += 4;
                if (s <= best.Shanten) return TurnAction.Ankan(k);
            }
            foreach (int k in o.KakanKinds)
            {
                counts[k] -= 1;
                int s = Shanten.Calculate(counts, melds);
                counts[k] += 1;
                if (s <= best.Shanten) return TurnAction.Kakan(k);
            }
        }

        var choice = threats.Count == 0 ? best : Defend(view, candidates, threats, unseen);
        if (!options.KaratenCheck && o.CanRiichi && choice.Shanten == 0 && o.RiichiDiscards.Any(r => r.Kind == choice.Tile.Kind))
            return TurnAction.Discard(choice.Tile, riichi: true);
        return WithRiichi(o, choice);
    }

    /// <summary>リーチできるならリーチする。ただし待ちが残っていなければ(空聴)黙って打つ。</summary>
    private static TurnAction WithRiichi(TurnOptions o, Candidate choice)
    {
        if (!o.CanRiichi || choice.Shanten > 0) return TurnAction.Discard(choice.Tile);
        bool canRiichi = o.RiichiDiscards.Any(r => r.Kind == choice.Tile.Kind);
        return TurnAction.Discard(choice.Tile, riichi: canRiichi && choice.Ukeire > 0);
    }

    /// <summary>
    /// 他家の攻撃(リーチ・3 つ鳴き)があるときの打牌。
    /// 聴牌を保てるなら基本は押す。一向聴は安全な前進牌があれば押す。それ以外はオリる。
    /// </summary>
    private Candidate Defend(PlayerView view, List<Candidate> candidates, List<Threat> threats, int[] unseen)
    {
        var safe = threats.ToDictionary(t => t.Player.Seat, t => DefensiveAgent.SafeKinds(view, t.Player));
        int DangerOf(Candidate c) => threats.Sum(t =>
        {
            int d = DefensiveAgent.Danger(c.Tile.Kind, t.Player, unseen, safe[t.Player.Seat]);
            if (options.Kabe && d >= 9 && NoChance(c.Tile.Kind, unseen)) d = TileKinds.IsTerminal(c.Tile.Kind) ? 3 : 5;
            return t.IsRiichi ? d : d / 2;   // 鳴いている人は聴牌とは限らないので半分に見る
        });
        int riichiCount = Math.Max(1, threats.Count(t => t.IsRiichi));
        bool riichiThreat = threats.Any(t => t.IsRiichi);
        var best = candidates[0];
        Candidate Safest(IEnumerable<Candidate> list) => list.OrderBy(DangerOf).ThenBy(c => candidates.IndexOf(c)).First();

        // 聴牌を保てる: 待ちが 3 枚以上あるか、安全な牌で聴牌を保てるなら押す
        if (best.Shanten == 0)
        {
            var tenpai = candidates.Where(c => c.Shanten == 0).ToList();
            var safest = Safest(tenpai);
            if (options.SaferTenpai && DangerOf(safest) < DangerousTile * riichiCount) return safest.Ukeire >= best.Ukeire / 2 ? safest : best;
            if (best.Ukeire >= 3 || !riichiThreat || !options.TenpaiFold) return best;
            return Safest(candidates);   // 待ちが少なく、危ない牌しかない → オリる
        }

        // 一向聴: 向聴数を落とさない牌の中に十分安全なものがあれば前に進む
        if (best.Shanten < options.FoldShanten || !riichiThreat)
        {
            var keep = candidates.Where(c => c.Shanten == best.Shanten).ToList();
            var forward = Safest(keep);
            int limit = options.PushLimit + options.ValuePush * Math.Min(3, HandValue(view));
            if (DangerOf(forward) <= limit * riichiCount) return forward;
            if (!riichiThreat) return keep.Where(c => DangerOf(c) < DangerousTile).FirstOrDefault(forward);
        }

        // オリ: 最も安全な牌
        return Safest(candidates);
    }

    /// <summary>
    /// ノーチャンス: その牌で両面待ちになる形(n+1・n+2 か n-2・n-1)が、隣の牌が見えなくなっていてありえない。
    /// </summary>
    private static bool NoChance(int kind, int[] unseen)
    {
        if (TileKinds.IsHonor(kind)) return false;
        int n = TileKinds.NumberOf(kind);
        bool upper = n >= 8 || unseen[kind + 1] == 0;   // n+1・n+2 の両面がありえない
        bool lower = n <= 2 || unseen[kind - 1] == 0;   // n-2・n-1 の両面がありえない
        return upper && lower;
    }

    /// <summary>手の打点の目安: 手牌と副露のドラ・赤ドラの枚数と、役牌の刻子・対子の数。</summary>
    private static int HandValue(PlayerView view)
    {
        var doraKinds = view.DoraIndicators.Select(t => TileKinds.DoraFromIndicator(t.Kind, view.Rules.IsSanma)).ToList();
        var tiles = view.Closed.Concat(view.Melds.SelectMany(m => m.Tiles)).ToList();
        int value = tiles.Sum(t => doraKinds.Count(d => d == t.Kind) + (t.IsRed ? 1 : 0));
        value += view.Players[view.Seat].KitaCount;   // 抜いた北(3 人打ち)も 1 枚 1 翻
        var counts = view.ClosedCounts();
        for (int k = 27; k < TileKinds.Count; k++)
            if (AiUtil.IsYakuhai(view, k) && (counts[k] >= 2 || view.Melds.Any(m => m.Kind == k && m.Type != MeldType.Chi))) value++;
        return value;
    }

    // ───── 鳴き ─────

    public Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions o) => Task.FromResult(ChooseCall(view, o));

    private CallDecision ChooseCall(PlayerView view, CallOptions o)
    {
        if (o.CanRon) return CallDecision.Ron;
        if (view.IsRiichi) return CallDecision.Pass;

        var counts = view.ClosedCounts();
        int melds = view.Melds.Count;
        int current = Shanten.Calculate(counts, melds);
        int kind = o.Tile.Kind;
        bool menzen = melds == 0;

        // リーチ者がいて聴牌していなければ、鳴いて手を短くしない
        if (Threats(view, false).Count > 0 && current > 0) return CallDecision.Pass;

        var calls = new List<(CallDecision Decision, int[] Used)>();
        if (o.CanPon) calls.Add((CallDecision.Pon(), [kind, kind]));
        foreach (var pair in o.ChiCandidates) calls.Add((CallDecision.Chi(pair), pair.Select(t => t.Kind).ToArray()));

        (CallDecision Decision, int Shanten)? best = null;
        foreach (var (decision, used) in calls)
        {
            int after = ShantenAfterCall(counts, melds, used);
            bool yakuhaiPon = decision.Type == CallType.Pon && AiUtil.IsYakuhai(view, kind);
            if (yakuhaiPon && !options.MenzenCallLimit) return decision;   // 役牌は必ずポン(Lv2・Lv3 と同じ)
            // 役が付かない鳴きはしない(役牌のポンはそれ自体が役)
            bool lateTenpai = options.LateTenpaiWall > 0 && view.WallRemaining <= options.LateTenpaiWall && after == 0 && current > 0;
            if (lateTenpai) { if (best is not { } lb || after < lb.Shanten) best = (decision, after); continue; }
            if (!yakuhaiPon && !HasYakuAfterCall(view, counts, used, kind, options)) continue;
            // 前に進まない鳴きはしない(役牌のポンは、悪くならなければする)
            if (yakuhaiPon ? after > current : after >= current) continue;
            // 門前の一向聴・聴牌からは、聴牌になる鳴きだけ(リーチの方が打点が高い)
            if (options.MenzenCallLimit && menzen && current <= 1 && after > 0) continue;
            // 遠い手(三向聴以上)の役牌以外の鳴きは、手が安くなるだけなのでしない
            if (options.FarCallLimit && !yakuhaiPon && current >= 3) continue;
            if (best is not { } b || after < b.Shanten) best = (decision, after);
        }
        return best?.Decision ?? CallDecision.Pass;
    }

    /// <summary>鳴いた後に役が付く見込みがあるか(役牌の副露・喰いタン・混一色)。</summary>
    private static bool HasYakuAfterCall(PlayerView view, int[] counts, int[] used, int calledKind, Options options)
    {
        if (view.Melds.Any(m => m.Type != MeldType.Chi && AiUtil.IsYakuhai(view, m.Kind))) return true;
        // 役牌の対子を持っていれば、あとで鳴ける・重ねられる
        for (int k = 27; k < TileKinds.Count && options.YakuhaiPairCalls; k++)
            if (counts[k] >= 2 && AiUtil.IsYakuhai(view, k) && !used.Contains(k)) return true;
        if (!options.ExpandedCalls) return false;

        var tiles = new List<int>();
        for (int k = 0; k < TileKinds.Count; k++)
            for (int i = 0; i < counts[k]; i++) tiles.Add(k);
        foreach (var m in view.Melds) tiles.AddRange(m.Tiles.Select(t => t.Kind));
        tiles.Add(calledKind);

        // 喰いタン: 么九牌が 1 枚以下(1 枚なら切ればよい)
        if (view.Rules.Kuitan && tiles.Count(TileKinds.IsTerminalOrHonor) <= 1 && TileKinds.IsSimple(calledKind)
            && view.Melds.All(m => m.Tiles.All(t => TileKinds.IsSimple(t.Kind)))) return true;

        if (!options.HonitsuCalls) return false;
        // 混一色: 1 種類の数牌と字牌だけで、ほかの数牌が 2 枚以下
        foreach (var suit in new[] { Suit.Man, Suit.Pin, Suit.Sou })
        {
            int off = tiles.Count(k => !TileKinds.IsHonor(k) && TileKinds.SuitOf(k) != suit);
            bool meldsOk = view.Melds.All(m => m.Tiles.All(t => TileKinds.IsHonor(t.Kind) || TileKinds.SuitOf(t.Kind) == suit));
            if (off <= 2 && meldsOk && (TileKinds.IsHonor(calledKind) || TileKinds.SuitOf(calledKind) == suit)) return true;
        }
        return false;
    }

    /// <summary>手牌から used の牌を抜いて鳴いた後、最良の打牌をしたときの向聴数。</summary>
    private static int ShantenAfterCall(int[] counts, int melds, int[] used)
    {
        var c = (int[])counts.Clone();
        foreach (int k in used) c[k]--;
        int best = int.MaxValue;
        for (int k = 0; k < TileKinds.Count; k++)
        {
            if (c[k] == 0) continue;
            c[k]--;
            best = Math.Min(best, Shanten.Calculate(c, melds + 1));
            c[k]++;
        }
        return best;
    }

    // ───── 打牌の評価 ─────

    /// <summary>打牌候補 1 つの評価。</summary>
    /// <param name="Score">大きいほど良い(受け入れ枚数・先読みの広さから、打点を落とす分を引いたもの)。</param>
    public readonly record struct Candidate(Tile Tile, int Shanten, int Ukeire, double Score, int Isolation);

    /// <summary>打牌候補を良い順に並べる(向聴数が小さい → 点が高い → 孤立した牌)。</summary>
    public List<Candidate> Evaluate(PlayerView view, IReadOnlyList<Tile> discards, int[] counts, int melds, int[] unseen)
    {
        var doraKinds = view.DoraIndicators.Select(t => TileKinds.DoraFromIndicator(t.Kind, view.Rules.IsSanma)).ToList();
        var list = new List<Candidate>();
        // 同じ種類の牌は 1 回だけ評価する(赤ドラは残したいので、通常の牌を優先して候補にする)
        foreach (var tile in discards.OrderBy(t => t.IsRed).GroupBy(t => t.Kind).Select(g => g.First()))
        {
            int k = tile.Kind;
            counts[k]--;
            int s = Shanten.Calculate(counts, melds);
            int uke = AiUtil.Ukeire(counts, melds, unseen, s);
            double score = uke;
            int iso = AiUtil.Isolation(view, counts, k);
            counts[k]++;

            // 打点を落とす牌は、受け入れが少し広くなる程度なら残す
            double penalty = 0;   // 受け入れ何枚分か(ValueWeight を掛ける)
            penalty += doraKinds.Count(d => d == k);
            if (tile.IsRed) penalty += 1;
            if (counts[k] == 2 && TileKinds.IsHonor(k) && AiUtil.IsYakuhai(view, k)) penalty += 1;
            penalty *= options.ValueWeight;
            // 見えていない枚数が 0 の字牌(もう重ならない)は先に切る
            if (TileKinds.IsHonor(k) && counts[k] == 1 && unseen[k] == 0) penalty -= 1;
            list.Add(new Candidate(tile, s, uke, score - penalty, iso));
        }

        // Lv5: 一向聴に取れる打牌のうち、受け入れの広い 5 つだけを 1 手先まで読む(ブラウザでも重くならないよう数を絞る)
        if (lookahead && list.Count > 0 && list.Min(c => c.Shanten) == 1)
        {
            var top = list.Where(c => c.Shanten == 1).OrderByDescending(c => c.Ukeire).Take(LookaheadWidth).Select(c => c.Tile.Id).ToHashSet();
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                if (c.Shanten != 1) continue;
                if (!top.Contains(c.Tile.Id)) { list[i] = c with { Score = c.Score - 1000 }; continue; }   // 読まなかった打牌は後回し
                counts[c.Tile.Kind]--;
                double quality = TenpaiQuality(counts, melds, unseen) / 4.0;
                counts[c.Tile.Kind]++;
                list[i] = c with { Score = c.Score - c.Ukeire + quality };
            }
        }
        return list
            .OrderBy(c => c.Shanten)
            .ThenByDescending(c => c.Score)
            .ThenByDescending(c => c.Isolation)
            .ToList();
    }

    /// <summary>
    /// 一向聴の手(13 枚)の先読み: 引くと聴牌になる牌ごとに、聴牌したときの最も広い待ちの枚数を掛けて足す。
    /// 受け入れ枚数が同じでも、良い形(両面など)の聴牌になりやすい打牌ほど大きくなる。
    /// </summary>
    private static int TenpaiQuality(int[] counts, int melds, int[] unseen)
    {
        int total = 0;
        for (int draw = 0; draw < TileKinds.Count; draw++)
        {
            if (unseen[draw] == 0 || counts[draw] >= 4) continue;
            counts[draw]++;
            unseen[draw]--;
            if (Shanten.Calculate(counts, melds) == 0)
            {
                int bestWait = 0;
                for (int d = 0; d < TileKinds.Count; d++)
                {
                    if (counts[d] == 0) continue;
                    counts[d]--;
                    if (Shanten.Calculate(counts, melds) == 0) bestWait = Math.Max(bestWait, AiUtil.Ukeire(counts, melds, unseen, 0));
                    counts[d]++;
                }
                total += (unseen[draw] + 1) * bestWait;
            }
            unseen[draw]++;
            counts[draw]--;
        }
        return total;
    }

    // ───── 相手の攻撃 ─────

    private readonly record struct Threat(PublicPlayerInfo Player, bool IsRiichi);

    /// <summary>攻撃してきている他家: リーチした人と、3 つ以上鳴いている人。</summary>
    private static List<Threat> Threats(PlayerView view, bool openHands) =>
        view.Players
            .Where(p => p.Seat != view.Seat && (p.IsRiichi || (openHands && p.Melds.Count >= 3)))
            .Select(p => new Threat(p, p.IsRiichi))
            .ToList();
}
