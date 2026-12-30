using Mahjong.Core;
using Mahjong.Engine;
using Mahjong.Web.Components;

namespace Mahjong.Web.Tests;

/// <summary>勝利演出の「誰の、どの牌でロンしたか」の言い方。</summary>
public class WinBannerTests
{
    private static readonly Tile North = new((int)TileKind.North * 4);
    private static readonly Tile FiveM = new((int)TileKind.M5 * 4);

    private static WinInfo Win(Tile tile, params string[] yaku) =>
        new(0, 1, new ScoreResult { Han = 1, Yaku = yaku.Select(y => new YakuHan(y, 1)).ToList() }, [], tile);

    private static PlayerView View(IReadOnlyList<RiverTile> loserRiver, int loserKita = 0, IReadOnlyList<Meld>? loserMelds = null)
    {
        PublicPlayerInfo P(int seat) => seat == 1
            ? new(1, 35000, TileKind.South, loserMelds ?? [], loserRiver, false, 13, loserKita)
            : new(seat, 35000, TileKind.East, [], [], false, 13);
        return new PlayerView(0, [], [], null, false, [P(0), P(1), P(2)], [], TileKind.East, TileKind.East, 1, 0, 0, 0, 30, RuleSet.Sanma);
    }

    [Fact]
    public void 河の最後の牌でロンしたら捨て牌()
    {
        Assert.Equal("の捨て牌でロン", WinBanner.RonFrom(Win(FiveM, "立直"), 1, View([new RiverTile(FiveM, false, false)])));
        // 北を捨てたときも捨て牌(抜いた北ではない)
        Assert.Equal("の捨て牌でロン", WinBanner.RonFrom(Win(North, "立直"), 1, View([new RiverTile(North, false, false)], loserKita: 1)));
    }

    [Fact]
    public void 抜いた北でロンしたら抜いた北()
    {
        Assert.Equal("が抜いた北でロン", WinBanner.RonFrom(Win(North, "白"), 1, View([new RiverTile(FiveM, false, false)], loserKita: 1)));
    }

    [Fact]
    public void 槍槓は槓した牌_国士無双の暗槓の槍槓も()
    {
        Assert.Equal("の槓した牌でロン(槍槓)", WinBanner.RonFrom(Win(FiveM, "槍槓", "断么九"), 1, View([])));
        // 国士無双は役満なので「槍槓」の役が付かないが、河に無い牌なので槓した牌
        var nineP = new Tile((int)TileKind.P9 * 4);
        var ankan = new Meld(MeldType.Ankan, Enumerable.Range(0, 4).Select(i => new Tile((int)TileKind.P9 * 4 + i)).ToList(), 1);
        Assert.Equal("の槓した牌でロン(槍槓)", WinBanner.RonFrom(Win(nineP, "国士無双"), 1, View([new RiverTile(FiveM, false, false)], loserMelds: [ankan])));
    }

    [Fact]
    public void 場が分からないときは捨て牌()
    {
        Assert.Equal("の捨て牌でロン", WinBanner.RonFrom(Win(FiveM, "立直"), 1, null));
    }
}

/// <summary>勝利演出(誰が誰の牌で和了したか)を見せる長さ。</summary>
public class WinBannerTimingTests
{
    // 勝利演出は「ロン」「ツモ」の画像のあと 1.1 秒後から 0.5 秒かけて出てくる(app.css の .win-banner)
    private const int BannerShownAtMs = 1100 + 500;

    [Fact]
    public void ひとりとヒロインのモードは勝利演出を3秒見せてから結果を出す()
    {
        var session = new Mahjong.Web.Game.GameSession(new Mahjong.AI.AgentFactory(), ScoreCalculator.CreateDefault());
        Assert.Equal(3000, session.WinResultDelayMs - BannerShownAtMs);
        Assert.Equal(1500, session.ResultDelayMs);   // 流局はこれまでどおり
    }

    [Fact]
    public void 対戦モードも勝利演出を3秒見せてから結果を出す()
    {
        var timing = new Mahjong.Online.BattleTiming();
        RoundResult Result(RoundEndType type) => new() { Type = type, ScoreDeltas = [0, 0, 0, 0], DealerContinues = false };
        Assert.Equal(3000, timing.ResultDelayOf(Result(RoundEndType.Ron)) - BannerShownAtMs);
        Assert.Equal(3000, timing.ResultDelayOf(Result(RoundEndType.Tsumo)) - BannerShownAtMs);
        Assert.Equal(timing.ResultDelayMs, timing.ResultDelayOf(Result(RoundEndType.ExhaustiveDraw)));
    }
}
