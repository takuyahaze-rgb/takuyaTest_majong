using Mahjong.Engine;
using Mahjong.Online;
using Mahjong.Web.Components;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>対戦のスコアシートをこの端末に保存し、部屋番号から呼び出す(ScoreSheetStore・ScoreSheetEditor.FromSaved)のテスト。</summary>
public class ScoreSheetStoreTests
{
    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    private static readonly string[] Names = ["たろう", "はなこ", "CPU1", "CPU2"];

    private static ScoreBookEntry Entry(int[] scores, int minute) =>
        new(Names, scores, 25000, 4)
        {
            Keys = ["p1", "p2", "cpu:CPU1", "cpu:CPU2"],
            StartedUtc = new DateTime(2027, 1, 2, 3, minute, 0, DateTimeKind.Utc),
            EndedUtc = new DateTime(2027, 1, 2, 3, minute + 20, 0, DateTimeKind.Utc),
        };

    [Fact]
    public async Task 保存したスコアシートを部屋番号で探せ_同じ続きは入れ替え_別の日の同じ番号は別に残す()
    {
        var storage = new MemoryStorage();
        var store = new ScoreSheetStore(storage);
        var first = Entry([35000, 20000, 25000, 20000], 0);
        var second = Entry([30000, 30000, 20000, 20000], 30);
        await store.SaveAsync("0927", "0927", [first], new DateTime(2027, 1, 2, 3, 20, 0, DateTimeKind.Utc));
        await store.SaveAsync("0927", "0927", [first, second], new DateTime(2027, 1, 2, 3, 50, 0, DateTimeKind.Utc));   // 同じ続き → 入れ替え
        var saved = await store.LoadAsync();
        Assert.Single(saved);
        Assert.Equal(2, saved[0].Entries.Count);
        Assert.Equal(new DateTime(2027, 1, 2, 3, 30, 0, DateTimeKind.Utc), saved[0].Entries[1].StartedUtc);   // 時刻・印も残る
        Assert.Equal("p2", saved[0].Entries[1].Keys![1]);

        // 別の日に同じ番号の部屋で打った → 別に残し、新しい方を先に
        var other = Entry([40000, 20000, 20000, 20000], 0) with { StartedUtc = new DateTime(2027, 1, 9, 3, 0, 0, DateTimeKind.Utc) };
        await store.SaveAsync("0927", "0927", [other], new DateTime(2027, 1, 9, 3, 20, 0, DateTimeKind.Utc));
        saved = await store.LoadAsync();
        Assert.Equal(2, saved.Count);
        Assert.Same(saved[0], ScoreSheetStore.Find(saved, "0927")[0]);
        Assert.Equal(new DateTime(2027, 1, 9, 3, 0, 0, DateTimeKind.Utc), saved[0].Entries[0].StartedUtc);

        // 全角の数字・前後の空白でも見つかる。部屋主が入れ直した部屋番号(Room)でも、部屋の番号(Code)でも見つかる
        Assert.Equal(2, ScoreSheetStore.Find(saved, " ０９２７ ").Count);
        await store.SaveAsync("大会A", "5555", [first], DateTime.UtcNow);
        saved = await store.LoadAsync();
        Assert.Single(ScoreSheetStore.Find(saved, "大会ａ"));
        Assert.Single(ScoreSheetStore.Find(saved, "5555"));
        Assert.Empty(ScoreSheetStore.Find(saved, "1111"));
        Assert.Empty(ScoreSheetStore.Find(saved, ""));
    }

    [Fact]
    public async Task 残すのは新しい20個までで_壊れたデータは無かったことにする()
    {
        var storage = new MemoryStorage();
        var store = new ScoreSheetStore(storage);
        for (int i = 0; i < ScoreSheetStore.MaxSheets + 3; i++)
            await store.SaveAsync($"{1000 + i}", $"{1000 + i}", [Entry([35000, 20000, 25000, 20000], 0)], DateTime.UtcNow);
        var saved = await store.LoadAsync();
        Assert.Equal(ScoreSheetStore.MaxSheets, saved.Count);
        Assert.Equal($"{1000 + ScoreSheetStore.MaxSheets + 2}", saved[0].Room);

        storage.Data[ScoreSheetStore.Key] = "{壊れている";
        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public void 保存したスコアシートから表の名前と各回の点を作り_人数が違えば入れない()
    {
        var entries = new[] { Entry([35000, 20000, 25000, 20000], 0), Entry([30000, 30000, 20000, 20000], 30) };
        var loaded = ScoreSheetEditor.FromSaved(entries, 4);
        Assert.NotNull(loaded);
        Assert.Equal(Names, loaded.Value.Names);
        Assert.Equal([10.0, -5.0, 0.0, -5.0], loaded.Value.Rows[0].Select(v => v!.Value));
        Assert.Equal([5.0, 5.0, -5.0, -5.0], loaded.Value.Rows[1].Select(v => v!.Value));
        Assert.Null(ScoreSheetEditor.FromSaved(entries, 3));

        // 表に入る行(20 行)より多いときは、古い行をまとめて 1 行目にする(合計は変わらない)
        var many = Enumerable.Range(0, 25).Select(i => Entry([26000, 24000, 25000, 25000], 0)).ToArray();
        var merged = ScoreSheetEditor.FromSaved(many, 4)!.Value;
        Assert.Equal(ManualScoreBook.MaxRows, merged.Rows.Count);
        Assert.Equal(6.0, merged.Rows[0][0]);
        Assert.Equal(25.0, merged.Rows.Sum(r => r[0] ?? 0));
    }

    [Fact]
    public async Task 対戦で終局した画面が届くと_スコアシートをこの端末に保存する()
    {
        var storage = new MemoryStorage();
        var client = new BattleClient(storage) { WantedRoom = "1234" };
        client.OnRoom(new RoomState("1234", [new SeatInfo(0, "a", true, true)], new BattleSettings(), 0, false) { Version = 1 });
        var entries = new[] { Entry([35000, 20000, 25000, 20000], 0) };
        client.OnSnapshot(new BattleSnapshot { Version = 5, ScoreBook = entries, FinalResult = new GameResult([35000, 20000, 25000, 20000], [0, 2, 1, 3], 8) });
        var saved = await client.Sheets.LoadAsync();
        Assert.Single(saved);
        Assert.Equal("1234", saved[0].Code);
        Assert.Equal("1234", saved[0].Room);
        Assert.Single(saved[0].Entries);
    }
}
