using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者が URL の設定で決める好感度(hearts=)と告白済み(confessed=)。</summary>
public class UrlAffectionTests
{
    private const string BaseUri = "https://example.com/app/";

    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    [Fact]
    public void ヒロインモードがあるときだけ好感度と告白済みをURLに入れる()
    {
        var hearts = new Dictionary<string, int> { ["miu"] = 9, ["rena"] = 3, ["nobody"] = 1 };
        string[] confessed = ["miu", "rena", "nobody"];
        Assert.Equal(BaseUri + "?modes=normal,heroine&confessed=rena,miu&hearts=rena:3,miu:5",
            GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], confessed: confessed, hearts: hearts));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], confessed: confessed, hearts: hearts));
    }

    [Fact]
    public void URLの好感度と告白済みを読む()
    {
        Assert.Equal(["rena", "miu"], GameModes.ParseConfessed("miu, rena,xyz"));
        Assert.Empty(GameModes.ParseConfessed(null));
        var hearts = GameModes.ParseHearts("rena:3,miu:7,hiyori:-1,xyz:2,mitsuki:abc,bad");
        Assert.Equal(3, hearts["rena"]);
        Assert.Equal(5, hearts["miu"]);      // 5 個まで
        Assert.Equal(0, hearts["hiyori"]);   // 0 個から
        Assert.Equal(3, hearts.Count);
    }

    [Fact]
    public void URL管理で好感度と告白済みだけを変える()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,heroine&seed=4");
        var list = ShareLinkList.Empty.Add(link)
            .SetConfessed(link.Id, ["mitsuki"])
            .SetHearts(link.Id, new Dictionary<string, int> { ["rena"] = 2 });
        var changed = list.Find(link.Id)!;
        Assert.Equal("modes=normal,heroine&seed=4&confessed=mitsuki&hearts=rena:2", changed.Query);
        Assert.Equal(["mitsuki"], ShareLinks.ConfessedOf(changed));
        Assert.Equal(2, ShareLinks.HeartsOf(changed)["rena"]);

        // 外すと設定から消える
        var cleared = list.SetConfessed(link.Id, []).SetHearts(link.Id, new Dictionary<string, int>()).Find(link.Id)!;
        Assert.Equal("modes=normal,heroine&seed=4", cleared.Query);
    }

    [Fact]
    public async Task URLの告白済みはどの端末でも告白済みになり端末には保存しない()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        store.SetGranted(["rena", "xyz"]);
        Assert.True(store.IsConfessed("rena"));
        Assert.False(store.IsConfessedOnDevice("rena"));
        Assert.False(store.ShouldConfess("rena"));   // 告白済みなので、ハートが 5 個でも告白の場面は出さない
        Assert.DoesNotContain(storage.Data.Keys, k => k.Contains("confessed"));

        // URL から外すと告白前に戻る(この端末で告白されていれば告白済みのまま)
        await store.ConfessAsync("miu");
        store.SetGranted([]);
        Assert.False(store.IsConfessed("rena"));
        Assert.True(store.IsConfessed("miu"));
    }

    [Fact]
    public async Task URLの好感度は値が変わったときだけ入れてそのあとは遊んだ分増える()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        var hearts = new Dictionary<string, int> { ["rena"] = 3 };

        await store.ApplyUrlHeartsAsync("abc", hearts);
        Assert.Equal(3, store.GetHearts("rena"));
        await store.AddHeartAsync("rena");   // 和了して増えた
        await store.ApplyUrlHeartsAsync("abc", hearts);   // 開き直しても戻さない
        Assert.Equal(4, store.GetHearts("rena"));

        // 管理者が数を変えたら、次に開いたときにその数になる
        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 1 });
        Assert.Equal(1, store.GetHearts("rena"));

        // 別の URL で開いたら、その URL の数を入れる
        await store.ApplyUrlHeartsAsync("other", new Dictionary<string, int> { ["rena"] = 1 });
        await store.AddHeartAsync("rena");
        Assert.Equal(2, store.GetHearts("rena"));

        // 好感度をすべてリセットしたら、次に開いたときにもう一度入れる
        await store.ResetAsync();
        await store.ApplyUrlHeartsAsync("other", new Dictionary<string, int> { ["rena"] = 1 });
        Assert.Equal(1, store.GetHearts("rena"));
    }

    [Fact]
    public async Task URLで好感度を最大より少なくしたら前にこの端末で告白された印は消える()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        await store.SetHeartsAsync("rena", Heroine.MaxHearts);
        await store.ConfessAsync("rena");   // 前にこの端末で告白された
        await store.SetHeartsAsync("miu", Heroine.MaxHearts);
        await store.ConfessAsync("miu");    // URL で決めない子はそのまま

        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 3 });
        Assert.Equal(3, store.GetHearts("rena"));
        Assert.False(store.IsConfessed("rena"));
        Assert.True(store.IsConfessed("miu"));

        // 読み込み直しても告白済みに戻らない
        var reloaded = new AffectionStore(storage);
        await reloaded.LoadAsync();
        Assert.False(reloaded.IsConfessed("rena"));

        // 遊んでハートが最大になって告白されたら、同じ URL で開き直しても消さない
        await reloaded.SetHeartsAsync("rena", Heroine.MaxHearts);
        await reloaded.ConfessAsync("rena");
        await reloaded.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 3 });
        Assert.True(reloaded.IsConfessed("rena"));
    }

    [Fact]
    public async Task すでにURLを開いた端末でも_ハートが足りないのに残っている告白の印は消える()
    {
        // 直す前の版で URL を開いて、ハート 3 なのに告白済みのままになっていた端末
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 3 });
        await storage.SetAsync("mahjong.confessed.rena", "1");

        var reopened = new AffectionStore(storage);
        await reopened.LoadAsync();
        Assert.True(reopened.IsConfessed("rena"));
        await reopened.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 3 });
        Assert.False(reopened.IsConfessed("rena"));
    }

    [Fact]
    public async Task URLの好感度を変えないに戻してから同じ数に決め直すともう一度入る()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();

        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 5 });
        await store.SetHeartsAsync("rena", 2);   // 管理者画面などで減らした
        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int>());   // 管理者が「変えない」に戻した
        Assert.Equal(2, store.GetHearts("rena"));   // 戻しただけでは変えない

        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 5 });   // もう一度 5 に決めた
        Assert.Equal(5, store.GetHearts("rena"));

        // 別の URL で開いたときは、ほかの URL で入れた印は消さない
        await store.ApplyUrlHeartsAsync("other", new Dictionary<string, int>());
        await store.SetHeartsAsync("rena", 2);
        await store.ApplyUrlHeartsAsync("abc", new Dictionary<string, int> { ["rena"] = 5 });
        Assert.Equal(2, store.GetHearts("rena"));
    }

    /// <summary>
    /// 管理者画面で告白済みにした設定が、スマホで URL を開いたときに告白済み(アルバムが開く)になるまでを通しで確かめる。
    /// 発行するとき・発行したあとに反映するとき・URL 管理で付けるときの 3 通り。
    /// </summary>
    [Fact]
    public async Task 管理者画面で告白済みにするとスマホで開いた端末でも告白済みになる()
    {
        // 管理者画面: 告白済みを付けずに発行し、スマホに送った
        string issuedQuery = ShareLinks.QueryOf(GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine]));
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, issuedQuery);
        var list = ShareLinkList.Empty.Add(link);
        Assert.False(await OpenOnPhoneAsync(list, link.Id, "rena"));

        // 発行したあとに「💌 告白済み」を押して「今の設定をこの URL に反映する」
        string withConfessed = ShareLinks.QueryOf(GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Heroine], confessed: ["rena"]));
        Assert.NotEqual(issuedQuery, withConfessed);   // 画面に「まだ入っていません」と出る
        Assert.True(await OpenOnPhoneAsync(list.SetQuery(link.Id, withConfessed), link.Id, "rena"));

        // URL 管理画面で「💌 告白済み」を押す
        Assert.True(await OpenOnPhoneAsync(list.SetConfessed(link.Id, ["miu"]), link.Id, "miu"));

        // 告白済みを付けて発行する
        var issued = new ShareLink("xyz234defg", DateTimeOffset.Now, true, withConfessed);
        Assert.True(await OpenOnPhoneAsync(ShareLinkList.Empty.Add(issued), issued.Id, "rena"));
    }

    /// <summary>
    /// スマホ(何も保存していない端末)で ?t=ID を開いたときと同じ手順で、その子が告白済み(アルバムが開く)になるか。
    /// 一覧は公開する links.json と同じく、文字にしてから読み直す。
    /// </summary>
    private static async Task<bool> OpenOnPhoneAsync(ShareLinkList published, string id, string heroineId)
    {
        var list = ShareLinks.FromJson(ShareLinks.ToJson(published));
        var opened = System.Web.HttpUtility.ParseQueryString($"t={id}&mode=heroine");
        Assert.Equal(LinkStatus.Valid, ShareLinks.Check(list, opened["t"], out var link));
        var query = ShareLinks.Merge(opened, link!);

        var store = new AffectionStore(new MemoryStorage());
        store.SetGranted(GameModes.ParseConfessed(query["confessed"]));   // 開始画面を開いたとき(Home.OnInitializedAsync)
        await store.LoadAsync();                                          // ヒロインモードに入ったとき(EnterModeAsync)
        await store.ApplyUrlHeartsAsync(query["t"] ?? "", GameModes.ParseHearts(query["hearts"]));
        return store.IsConfessed(heroineId);
    }
}
