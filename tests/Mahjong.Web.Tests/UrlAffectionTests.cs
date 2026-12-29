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
}
