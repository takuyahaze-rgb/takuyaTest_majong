using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>好感度で手に入るもの(★1 以上でアイコン、★5 でキャラスタンプ・挿絵)。</summary>
public class HeroineRewardTests
{
    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    [Fact]
    public async Task ハートを一気に5にしても_アイコンとスタンプと挿絵が手に入る()
    {
        var storage = new MemoryStorage();
        storage.Data["mahjong.affection.rena"] = "5";   // ★1 を飛ばして、いきなり★5
        storage.Data["mahjong.affection.miu"] = "1";
        var store = new AffectionStore(storage);
        await store.LoadAsync();

        Assert.Equal(["rena", "miu"], HeroineCatalog.EarnedIcons(store.GetHearts, store.IsConfessed));
        Assert.True(store.HasRewards("rena"));    // 告白していなくても★5 なら開放
        Assert.False(store.IsConfessed("rena"));
        Assert.False(store.HasRewards("miu"));     // ★1 はアイコンだけ
        var stamps = HeroineCatalog.RewardStamps(store.HasRewards);
        Assert.Contains("rena_1", stamps);
        Assert.DoesNotContain("miu_1", stamps);
    }

    [Fact]
    public async Task アイコンを手に入れた知らせは1回だけで_開き直しても覚えている()
    {
        var storage = new MemoryStorage();
        var store = new AffectionStore(storage);
        await store.LoadAsync();
        Assert.False(store.IsIconGifted("rena"));
        await store.MarkIconGiftedAsync("rena");
        Assert.True(store.IsIconGifted("rena"));

        var reopened = new AffectionStore(storage);
        await reopened.LoadAsync();
        Assert.True(reopened.IsIconGifted("rena"));
        Assert.False(reopened.IsIconGifted("miu"));
    }
}
