using Mahjong.Core;
using Mahjong.Engine;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>ヒロインモード(モードの URL・好感度の保存)のテスト。</summary>
public class HeroineModeTests
{
    /// <summary>localStorage の代わりに辞書へ保存する。</summary>
    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    [Theory]
    [InlineData(null, GameMode.Normal)]
    [InlineData("", GameMode.Normal)]
    [InlineData("normal", GameMode.Normal)]
    [InlineData("heroine", GameMode.Heroine)]
    [InlineData("HEROINE", GameMode.Heroine)]
    [InlineData("unknown", GameMode.Normal)]
    public void URLのmodeからモードを決める(string? value, GameMode expected) =>
        Assert.Equal(expected, GameModes.Parse(value));

    [Fact]
    public void モードごとのURLを作る()
    {
        const string baseUri = "https://example.github.io/repo/";
        Assert.Equal(baseUri, GameModes.PlayUrl(baseUri, GameMode.Normal));
        Assert.Equal(baseUri + "?mode=heroine", GameModes.PlayUrl(baseUri, GameMode.Heroine));
        // 発行した URL を読み戻すと同じモードになる
        foreach (var mode in GameModes.All)
            Assert.Equal(mode, GameModes.Parse(GameModes.ToQuery(mode)));
    }

    [Fact]
    public async Task ハートは1つずつ増えて5個で止まる()
    {
        var store = new AffectionStore(new MemoryStorage());
        await store.LoadAsync();
        string id = HeroineCatalog.All[0].Id;

        for (int i = 1; i <= Heroine.MaxHearts; i++)
        {
            Assert.True(await store.AddHeartAsync(id));
            Assert.Equal(i, store.GetHearts(id));
        }
        Assert.False(await store.AddHeartAsync(id));
        Assert.Equal(Heroine.MaxHearts, store.GetHearts(id));
        // ほかの子は増えない
        Assert.Equal(0, store.GetHearts(HeroineCatalog.All[1].Id));
    }

    [Fact]
    public async Task 好感度と選んだ子は保存され次回読み込める()
    {
        var storage = new MemoryStorage();
        var first = new AffectionStore(storage);
        await first.LoadAsync();
        var h = HeroineCatalog.All[2];
        await first.SelectAsync(h.Id);
        await first.AddHeartAsync(h.Id);
        await first.AddHeartAsync(h.Id);

        var second = new AffectionStore(storage);
        await second.LoadAsync();
        Assert.Equal(2, second.GetHearts(h.Id));
        Assert.Equal(h.Id, second.SelectedId);

        await second.ResetAsync();
        var third = new AffectionStore(storage);
        await third.LoadAsync();
        Assert.Equal(0, third.GetHearts(h.Id));
    }

    [Fact]
    public async Task 壊れた保存値は0から5の範囲に直す()
    {
        var storage = new MemoryStorage();
        storage.Data["mahjong.affection." + HeroineCatalog.All[0].Id] = "99";
        storage.Data["mahjong.affection." + HeroineCatalog.All[1].Id] = "abc";
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        Assert.Equal(Heroine.MaxHearts, store.GetHearts(HeroineCatalog.All[0].Id));
        Assert.Equal(0, store.GetHearts(HeroineCatalog.All[1].Id));
    }

    [Fact]
    public void 自分が和了した局だけをハートの対象にする()
    {
        RoundResult Result(RoundEndType type, params int[] winners) => new()
        {
            Type = type,
            Wins = winners.Select(w => new WinInfo(w, null, null!, [], default)).ToList(),
            ScoreDeltas = [0, 0, 0, 0],
            DealerContinues = false,
        };

        Assert.True(AffectionStore.IsHumanWin(Result(RoundEndType.Tsumo, 0)));
        Assert.True(AffectionStore.IsHumanWin(Result(RoundEndType.Ron, 2, 0)));   // ダブロン
        Assert.False(AffectionStore.IsHumanWin(Result(RoundEndType.Ron, 1)));
        Assert.False(AffectionStore.IsHumanWin(Result(RoundEndType.ExhaustiveDraw)));
    }

    [Fact]
    public void 一言はハートの数に応じて選ぶ()
    {
        var h = HeroineCatalog.All[0];
        Assert.Equal(h.Reactions[0], h.Reaction(1));
        Assert.Equal(h.Reactions[4], h.Reaction(5));
        Assert.Equal(h.Reactions[4], h.Reaction(9));
        Assert.All(HeroineCatalog.All, x => Assert.Equal(Heroine.MaxHearts, x.Reactions.Count));
    }
}
