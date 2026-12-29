using System.Web;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>
/// 管理者画面でチェックしていないモードは、発行する URL にも、開いたときの遊べるモードにも入らない
/// (モードの組み合わせ 7 通りすべてを、すべての設定を既定から変えた状態で確かめる)。
/// </summary>
public class ShareUrlModesTests
{
    public static TheoryData<GameMode[]> AllCombinations()
    {
        var data = new TheoryData<GameMode[]>();
        var all = GameModes.All.ToArray();
        for (int bits = 1; bits < 1 << all.Length; bits++)
            data.Add(all.Where((_, i) => (bits & (1 << i)) != 0).ToArray());
        return data;
    }

    /// <summary>すべての設定を既定から変えて URL を作る(管理者画面で全部いじったとき)。</summary>
    private static string UrlFor(GameMode[] modes)
    {
        var bgms = BgmSettings.Scenes.ToDictionary(s => s.Scene, _ => BgmSettings.None);
        var loveBgms = HeroineCatalog.All.ToDictionary(h => h.Id, _ => BgmSettings.Find("sunrise")!);
        var heroineVoices = new Dictionary<string, HeroineVoice>();   // 玲奈を標準の声に(既定と違う)
        return GameModes.ShareUrl("https://x/", modes, [Mahjong.AI.AiLevel.Random, Mahjong.AI.AiLevel.Random, Mahjong.AI.AiLevel.Random],
            TableSettings.All.First(t => !TableSettings.IsDefault(t)), Mahjong.AI.AiLevel.Random, 123,
            ["rena"], new Dictionary<string, int> { ["rena"] = 3 }, VoiceSettings.Standard, heroineVoices, VoiceSettings.Default, bgms, loveBgms);
    }

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void チェックしたモードだけが遊べるモードになる(GameMode[] modes)
    {
        var query = HttpUtility.ParseQueryString(ShareLinks.QueryOf(UrlFor(modes)));
        Assert.Equal(modes, GameModes.ParseAllowed(query["modes"], query["mode"]));
        // URL 管理画面の一覧の表示(ShareLinks.ModesOf)も同じ
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, ShareLinks.QueryOf(UrlFor(modes)));
        Assert.Equal(modes, ShareLinks.ModesOf(link));
        // ?t=ID で開いたときも同じ(一覧の設定を使う)
        var merged = ShareLinks.Merge(HttpUtility.ParseQueryString("?t=abc234defg"), link);
        Assert.Equal(modes, GameModes.ParseAllowed(merged["modes"], merged["mode"]));
    }

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void チェックしていないモードの設定はURLに入らない(GameMode[] modes)
    {
        var query = HttpUtility.ParseQueryString(ShareLinks.QueryOf(UrlFor(modes)));
        bool normal = modes.Contains(GameMode.Normal), heroine = modes.Contains(GameMode.Heroine), battle = modes.Contains(GameMode.Battle);
        // URL の文字に、チェックしていないモードの名前が出てこない
        string url = UrlFor(modes);
        if (!heroine) Assert.DoesNotContain("heroine", url);
        if (!battle) Assert.DoesNotContain("battle", url);
        if (!normal) Assert.DoesNotContain("normal", url);
        // ヒロインモードだけの設定
        foreach (var key in new[] { "confessed", "hearts", "hvoice", "hbgm", LoveBgm.Key })
            Assert.Equal(heroine, query[key] is not null);
        // 通常モード・オンライン対戦のメイン画面の BGM、モード選択画面の BGM
        Assert.Equal(normal, query["nbgm"] is not null);
        Assert.Equal(battle, query["obgm"] is not null);
        Assert.Equal(modes.Length > 1, query["mbgm"] is not null);
        // CPU の強さは通常・ヒロインモードの分だけ
        Assert.Equal(normal || heroine, query["cpu"] is not null);
    }
}
