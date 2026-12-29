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

    [Fact]
    public async Task 今の手番でできない操作は受け付けず待ち続ける()
    {
        // 北抜きを 2 回続けて押したときなど、前の画面のボタンの操作が次の手番に届いても、対局を止めない
        var agent = new WebHumanAgent(new Gate());
        var task = agent.ChooseTurnActionAsync(View(riichi: false), Options());
        agent.Submit(TurnAction.Kita());
        agent.Submit(TurnAction.Ankan(Drawn.Kind));
        agent.Submit(TurnAction.Discard(Other));   // 捨てられる牌ではない
        Assert.False(task.IsCompleted);
        agent.Submit(TurnAction.Discard(Drawn));
        Assert.Equal(Drawn.Id, (await task).Tile!.Value.Id);
    }

    [Fact]
    public async Task 今の問い合わせでできない鳴きは受け付けない()
    {
        var agent = new WebHumanAgent(new Gate());
        var call = new CallOptions(Other, 1, null, CanPon: false, CanDaiminkan: false, [], false);
        var task = agent.ChooseCallAsync(View(riichi: false), call);
        agent.Submit(CallDecision.Pon());
        agent.Submit(CallDecision.Ron);
        Assert.False(task.IsCompleted);
        agent.Submit(CallDecision.Pass);
        Assert.Equal(CallType.Pass, (await task).Type);
    }
}
