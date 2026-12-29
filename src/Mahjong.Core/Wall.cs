namespace Mahjong.Core;

/// <summary>
/// 牌山(王牌・ドラ表示牌を含む)。乱数シードが同じなら同じ牌山を再現する。
/// </summary>
/// <remarks>
/// 4 人打ちは 136 枚、3 人打ちは萬子の 2〜8 を抜いた 108 枚。末尾 14 枚を王牌とする。王牌の並びは
/// 0〜3 番目が嶺上牌、4・6・8・10・12 番目がドラ表示牌、5・7・9・11・13 番目が裏ドラ表示牌。
/// 3 人打ちは槓と北抜きで嶺上牌を 5 枚以上取ることがあり、5 枚目からは生きている牌山の最後尾から補う。
/// </remarks>
public sealed class Wall
{
    public const int TotalTiles = 136;
    public const int SanmaTotalTiles = 108;
    public const int DeadWallSize = 14;
    private const int MaxDoraIndicators = 5;

    private readonly Tile[] _tiles;
    private int _drawn;
    private int _rinshanDrawn;
    private int _revealedDora = 1;

    /// <summary>シードからシャッフルした牌山を作る。</summary>
    public Wall(int seed, RuleSet? rules = null)
    {
        rules ??= RuleSet.Default;
        _tiles = CreateAllTiles(rules.RedFiveCount, rules.IsSanma);
        var random = new Random(seed);
        // Fisher–Yates シャッフル
        for (int i = _tiles.Length - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (_tiles[i], _tiles[j]) = (_tiles[j], _tiles[i]);
        }
    }

    /// <summary>並び順を指定して牌山を作る(テスト・牌譜再現用)。136 枚なら 4 人打ち、108 枚なら 3 人打ち。</summary>
    public Wall(IReadOnlyList<Tile> orderedTiles)
    {
        if (orderedTiles.Count != TotalTiles && orderedTiles.Count != SanmaTotalTiles)
            throw new ArgumentException($"牌山は {TotalTiles} 枚(3 人打ちは {SanmaTotalTiles} 枚)必要です(指定 {orderedTiles.Count} 枚)。");
        if (orderedTiles.Select(t => t.Id).Distinct().Count() != orderedTiles.Count)
            throw new ArgumentException("牌 ID が重複しています。");
        if (orderedTiles.Count == SanmaTotalTiles && orderedTiles.Any(t => IsSanmaRemoved(t.Kind)))
            throw new ArgumentException("3 人打ちの牌山に萬子の 2〜8 が入っています。");
        _tiles = orderedTiles.ToArray();
    }

    /// <summary>3 人打ちで抜く牌(萬子の 2〜8)か。</summary>
    public static bool IsSanmaRemoved(int kind) => kind is >= 1 and <= 7;

    /// <summary>赤ドラ設定に従って全部の牌を ID 順に作る(3 人打ちは萬子の 2〜8 を抜くので、赤は 5p・5s だけになる)。</summary>
    public static Tile[] CreateAllTiles(int redFiveCount = 3, bool sanma = false)
    {
        var redIds = new HashSet<int>();
        int[] fiveKinds = [4, 13, 22];   // 5m, 5p, 5s
        for (int i = 0; i < Math.Min(redFiveCount, 3); i++) redIds.Add(fiveKinds[i] * 4);
        return Enumerable.Range(0, TotalTiles)
            .Where(id => !sanma || !IsSanmaRemoved(id / 4))
            .Select(id => new Tile(id, redIds.Contains(id))).ToArray();
    }

    /// <summary>3 人打ちの牌山か。</summary>
    public bool IsSanma => _tiles.Length == SanmaTotalTiles;

    /// <summary>牌山の全枚数(136 または 108)。</summary>
    public int Total => _tiles.Length;

    /// <summary>ツモれる残り枚数(嶺上牌を取るごとに海底が 1 枚ずつ手前になる)。</summary>
    public int Remaining => Total - DeadWallSize - _drawn - _rinshanDrawn;

    /// <summary>嶺上牌を取れる残り回数(4 人打ちは 4 回、3 人打ちは槓 4 回+北 4 枚の 8 回)。</summary>
    public int RinshanRemaining => (IsSanma ? 8 : 4) - _rinshanDrawn;

    /// <summary>全部の牌(並び順どおり)。テスト・牌譜用。</summary>
    public IReadOnlyList<Tile> AllTiles => _tiles;

    public Tile Draw()
    {
        if (Remaining <= 0) throw new InvalidOperationException("牌山にツモれる牌が残っていません。");
        return _tiles[_drawn++];
    }

    /// <summary>嶺上牌をツモる。</summary>
    public Tile DrawFromDeadWall()
    {
        if (RinshanRemaining <= 0 || Remaining <= 0) throw new InvalidOperationException("嶺上牌が残っていません。");
        int i = _rinshanDrawn++;
        // 王牌の嶺上牌 4 枚を使い切ったら、生きている牌山の最後尾から補う
        return i < 4 ? DeadWall(i) : _tiles[Total - DeadWallSize - 1 - (i - 4)];
    }

    /// <summary>槓ドラを 1 枚めくる。</summary>
    public void RevealDora()
    {
        if (_revealedDora >= MaxDoraIndicators) throw new InvalidOperationException("ドラ表示牌はこれ以上めくれません。");
        _revealedDora++;
    }

    public IReadOnlyList<Tile> DoraIndicators =>
        Enumerable.Range(0, _revealedDora).Select(i => DeadWall(4 + i * 2)).ToList();

    public IReadOnlyList<Tile> UraDoraIndicators =>
        Enumerable.Range(0, _revealedDora).Select(i => DeadWall(5 + i * 2)).ToList();

    /// <summary>表ドラの種類(表示牌の次の牌。3 人打ちは 1m の次が 9m)。</summary>
    public IReadOnlyList<TileKind> Doras =>
        DoraIndicators.Select(t => (TileKind)TileKinds.DoraFromIndicator(t.Kind, IsSanma)).ToList();

    /// <summary>裏ドラの種類。</summary>
    public IReadOnlyList<TileKind> UraDoras =>
        UraDoraIndicators.Select(t => (TileKind)TileKinds.DoraFromIndicator(t.Kind, IsSanma)).ToList();

    private Tile DeadWall(int index) => _tiles[Total - DeadWallSize + index];
}
