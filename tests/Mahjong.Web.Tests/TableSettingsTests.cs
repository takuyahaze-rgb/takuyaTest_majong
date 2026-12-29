using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者画面で選ぶ雀卓(URL の ?table=…)のテスト。</summary>
public class TableSettingsTests
{
    private const string BaseUri = "https://example.github.io/repo/";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("unknown")]
    public void 指定が無いか知らない値ならオリジナルの夕暮れのデッキ(string? value) =>
        Assert.Equal("sunset", TableSettings.Parse(value).Id);

    [Fact]
    public void 緑の羅紗にしたいときはURLに付ける() =>
        Assert.Equal(BaseUri + "?table=green", GameModes.PlayUrl(BaseUri, GameMode.Normal, null, TableSettings.Parse("green")));

    [Fact]
    public void 発行したURLを読み戻すと同じ卓になる()
    {
        foreach (var table in TableSettings.All)
        {
            string url = GameModes.PlayUrl(BaseUri, GameMode.Heroine, null, table);
            string? value = System.Web.HttpUtility.ParseQueryString(new Uri(url).Query)["table"];
            Assert.Equal(table, TableSettings.Parse(value));
        }
    }

    [Fact]
    public void 既定の卓ならURLに付けない()
    {
        Assert.Equal(BaseUri, GameModes.PlayUrl(BaseUri, GameMode.Normal, null, TableSettings.Default));
        Assert.Equal(BaseUri + "?mode=heroine&table=pink",
            GameModes.PlayUrl(BaseUri, GameMode.Heroine, CpuSettings.Default, TableSettings.Parse("pink")));
    }

    [Fact]
    public void 卓のIDは重ならない() =>
        Assert.Equal(TableSettings.All.Count, TableSettings.All.Select(t => t.Id).Distinct().Count());
}

/// <summary>URL 管理画面で、発行済みの URL の雀卓を読む。</summary>
public class ShareLinkTableTests
{
    [Fact]
    public void 発行済みのURLの雀卓を読む()
    {
        Assert.Equal("sunset", ShareLinks.TableOf(new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal")).Id);
        Assert.Equal("green", ShareLinks.TableOf(new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal&table=green")).Id);
    }
}
