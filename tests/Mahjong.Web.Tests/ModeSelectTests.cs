using Mahjong.AI;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者画面で遊べるモードを決めた URL と、開いたときのモード選択。</summary>
public class ModeSelectTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void モードが1つならmodeを付けて2つ以上ならmodesを付ける()
    {
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal]));
        Assert.Equal(BaseUri + "?mode=heroine", GameModes.ShareUrl(BaseUri, [GameMode.Heroine]));
        Assert.Equal(BaseUri + "?modes=normal,battle", GameModes.ShareUrl(BaseUri, [GameMode.Battle, GameMode.Normal]));
        Assert.Equal(BaseUri + "?modes=normal,heroine,battle", GameModes.ShareUrl(BaseUri, GameModes.All));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, []));   // 1 つも無ければ通常モードだけ
    }

    [Fact]
    public void シードは決めたときだけ付けてCPUは対戦モードだけなら付けない()
    {
        AiLevel[] levels = [AiLevel.Random, AiLevel.Strongest, AiLevel.Defensive];
        Assert.Equal(BaseUri + "?modes=normal,heroine&cpu=153&seed=42",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], levels, seed: 42));
        Assert.Equal(BaseUri + "?mode=battle&seed=7", GameModes.ShareUrl(BaseUri, [GameMode.Battle], levels, seed: 7));
        Assert.Equal(BaseUri + "?seed=-3", GameModes.PlayUrl(BaseUri, GameMode.Normal, seed: -3));
    }

    [Theory]
    [InlineData(null, null, "normal")]
    [InlineData(null, "heroine", "heroine")]
    [InlineData("heroine,battle", null, "heroine,battle")]
    [InlineData("battle, normal ,xyz,battle", "heroine", "normal,battle")]   // 並びは決まった順、知らない値・重複は無視
    [InlineData("xyz", "battle", "battle")]   // modes が使えなければ mode を見る
    public void 遊べるモードをURLから読む(string? modes, string? mode, string expected)
    {
        Assert.Equal(expected, string.Join(",", GameModes.ParseAllowed(modes, mode).Select(GameModes.ToQuery)));
    }

    [Fact]
    public void 開いたときのモードはmodeが遊べるならそれで2つ以上ならモード選択()
    {
        GameMode[] two = [GameMode.Normal, GameMode.Battle];
        Assert.Null(GameModes.InitialMode(two, null));
        Assert.Equal(GameMode.Battle, GameModes.InitialMode(two, "battle"));
        Assert.Equal(GameMode.Normal, GameModes.InitialMode(two, "normal"));
        Assert.Null(GameModes.InitialMode(two, "heroine"));   // 遊べないモードは開かない
        Assert.Null(GameModes.InitialMode(two, "xyz"));
        Assert.Equal(GameMode.Heroine, GameModes.InitialMode([GameMode.Heroine], null));
    }

    [Fact]
    public void 選んだモードをURLに入れたり外したりする()
    {
        string url = BaseUri + "?modes=normal,battle&seed=5";
        Assert.Equal(BaseUri + "?modes=normal,battle&seed=5&mode=battle", GameModes.WithMode(url, GameMode.Battle));
        Assert.Equal(url, GameModes.WithMode(BaseUri + "?modes=normal,battle&mode=normal&seed=5", null));
        Assert.Equal(BaseUri, GameModes.WithMode(BaseUri + "?mode=heroine", null));
    }

    [Fact]
    public void モード選択画面の札は対戦だけオンラインと出す()
    {
        Assert.Equal("1人用", GameModes.PlayerTag(GameMode.Normal));
        Assert.Equal("1人用", GameModes.PlayerTag(GameMode.Heroine));
        Assert.Equal("オンライン対戦", GameModes.PlayerTag(GameMode.Battle));
    }

    [Fact]
    public void バトルスタートから牌を出すまでの時間は1人用と対戦で同じ1秒()
    {
        Assert.Equal(1000, GameSession.StartEffectDefaultMs);
        Assert.Equal(GameSession.StartEffectDefaultMs, new Mahjong.Online.BattleTiming().StartEffectMs);
    }
}
