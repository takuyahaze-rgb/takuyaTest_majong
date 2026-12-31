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
    [InlineData("battle", GameMode.Battle)]
    [InlineData("unknown", GameMode.Normal)]
    public void URLのmodeからモードを決める(string? value, GameMode expected) =>
        Assert.Equal(expected, GameModes.Parse(value));

    [Fact]
    public void モードごとのURLを作る()
    {
        const string baseUri = "https://example.github.io/repo/";
        Assert.Equal(baseUri, GameModes.PlayUrl(baseUri, GameMode.Normal));
        Assert.Equal(baseUri + "?mode=heroine", GameModes.PlayUrl(baseUri, GameMode.Heroine));
        // 対戦モードの CPU の強さは待機画面で決めるので、URL には付けない。牌は通常の牌
        Assert.Equal(baseUri + "?mode=battle", GameModes.PlayUrl(baseUri, GameMode.Battle, [Mahjong.AI.AiLevel.Defensive, Mahjong.AI.AiLevel.Random, Mahjong.AI.AiLevel.Random]));
        Assert.Equal(GameModes.TileFolder(GameMode.Normal), GameModes.TileFolder(GameMode.Battle));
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
    public async Task 管理者が決めた出てくるヒロインはこの端末に保存し_初期設定に戻せる()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        var byUrl = GameModes.ParseHeroines("zundamon");
        Assert.Equal(["zundamon"], store.HeroinesOn(byUrl).Select(h => h.Id));   // 決めていなければ URL の設定
        await store.SetHeroineOverrideAsync(["miu", "nobody", "rena"]);   // 知らない ID は捨て、紹介の順に並べる
        Assert.Equal(["rena", "miu"], store.HeroinesOn(byUrl).Select(h => h.Id));
        var next = new AffectionStore(storage);
        await next.LoadAsync();
        Assert.Equal(["rena", "miu"], next.HeroineOverride);
        await next.SetHeroineOverrideAsync(null);
        Assert.Equal(["zundamon"], next.HeroinesOn(byUrl).Select(h => h.Id));
        Assert.Empty(storage.Data.Keys.Where(k => k == "mahjong.heroines.owner"));
        await next.SetHeroineOverrideAsync([]);   // 空も初期設定
        Assert.Null(next.HeroineOverride);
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
    public async Task ハートが5個で未告白なら告白され告白は保存される()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        string id = HeroineCatalog.All[1].Id;

        await store.SetHeartsAsync(id, Heroine.MaxHearts - 1);
        Assert.False(store.ShouldConfess(id));
        await store.AddHeartAsync(id);
        Assert.True(store.ShouldConfess(id));

        await store.ConfessAsync(id);
        Assert.False(store.ShouldConfess(id));   // 告白は 1 回だけ

        var next = new AffectionStore(storage);
        await next.LoadAsync();
        Assert.True(next.IsConfessed(id));
        Assert.False(next.IsConfessed(HeroineCatalog.All[0].Id));

        // 管理者画面で告白を戻すと、もう一度告白される
        await next.ResetConfessionAsync(id);
        Assert.True(next.ShouldConfess(id));
    }

    [Fact]
    public async Task 管理者画面でハートの数を直接変えられる()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        string id = HeroineCatalog.All[3].Id;

        await store.SetHeartsAsync(id, 3);
        Assert.Equal(3, store.GetHearts(id));
        await store.SetHeartsAsync(id, 99);
        Assert.Equal(Heroine.MaxHearts, store.GetHearts(id));
        await store.SetHeartsAsync(id, -1);
        Assert.Equal(0, store.GetHearts(id));

        await store.SetHeartsAsync(id, 2);
        await store.ConfessAsync(id);
        var next = new AffectionStore(storage);
        await next.LoadAsync();
        Assert.Equal(2, next.GetHearts(id));

        // すべてリセットすると告白も消える
        await next.ResetAsync();
        Assert.Equal(0, next.GetHearts(id));
        Assert.False(next.IsConfessed(id));
        Assert.DoesNotContain(storage.Data.Keys, k => !k.EndsWith("selected"));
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
