using Mahjong.Core;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>リーチ中の自動ツモ切りの判定。</summary>
public class AutoTsumogiriTests
{
    private static readonly Tile Drawn = new(Id: 8);    // 3m
    private static readonly Tile Other = new(Id: 40);   // 2p

    private static PlayerView View(bool riichi) => new(
        Seat: 0, Closed: [Other, Drawn], Melds: [], DrawnTile: Drawn, IsRiichi: riichi, Players: [],
        DoraIndicators: [], RoundWind: TileKind.East, SeatWind: TileKind.East, RoundNumber: 1, Dealer: 0,
        Honba: 0, RiichiSticks: 0, WallRemaining: 50, Rules: new RuleSet());

    private static TurnOptions Options(bool canTsumo = false, int[]? ankan = null) => new(
        DrawnTile: Drawn,
        TsumoScore: canTsumo ? new ScoreResult { Han = 1 } : null,
        Discards: [Drawn],
        RiichiDiscards: [],
        AnkanKinds: ankan ?? [],
        KakanKinds: [],
        CanKyuushu: false);

    [Fact]
    public void リーチ中はツモ牌を自動で捨てる()
    {
        var action = WebHumanAgent.AutoTsumogiri(View(riichi: true), Options());
        Assert.NotNull(action);
        Assert.Equal(TurnActionType.Discard, action!.Type);
        Assert.Equal(Drawn.Id, action.Tile!.Value.Id);
        Assert.False(action.Riichi);
    }

    [Fact]
    public void リーチしていなければ自動にしない() =>
        Assert.Null(WebHumanAgent.AutoTsumogiri(View(riichi: false), Options()));

    [Fact]
    public void ツモ和了できるときは人に選ばせる() =>
        Assert.Null(WebHumanAgent.AutoTsumogiri(View(riichi: true), Options(canTsumo: true)));

    [Fact]
    public void 暗槓できるときは人に選ばせる() =>
        Assert.Null(WebHumanAgent.AutoTsumogiri(View(riichi: true), Options(ankan: [Drawn.Kind])));

    [Fact]
    public async Task 人間の手番で自動ツモ切りなら入力待ちにならない()
    {
        var agent = new WebHumanAgent(new Gate());
        bool asked = false;
        agent.Changed += () => asked |= agent.Turn is not null;

        var action = await agent.ChooseTurnActionAsync(View(riichi: true), Options());

        Assert.Equal(Drawn.Id, action.Tile!.Value.Id);
        Assert.False(asked);
    }
}
