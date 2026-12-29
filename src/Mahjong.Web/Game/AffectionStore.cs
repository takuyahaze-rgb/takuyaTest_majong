using Mahjong.Engine;
using Microsoft.JSInterop;

namespace Mahjong.Web.Game;

/// <summary>文字列を保存する場所(ブラウザの localStorage。テストでは差し替える)。</summary>
public interface IKeyValueStorage
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
    Task RemoveAsync(string key);
}

/// <summary>
/// ブラウザの localStorage に保存する。JavaScript は書かず、ブラウザ標準の関数を C# から直接呼ぶ。
/// 保存先は端末(ブラウザ)ごとなので、別の端末では好感度は 0 から始まる。
/// </summary>
public sealed class BrowserStorage(IJSRuntime js) : IKeyValueStorage
{
    public async Task<string?> GetAsync(string key)
    {
        try { return await js.InvokeAsync<string?>("localStorage.getItem", key); }
        catch (JSException) { return null; }   // プライベートブラウズなどで使えないときは保存しない
    }

    public async Task SetAsync(string key, string value)
    {
        try { await js.InvokeVoidAsync("localStorage.setItem", key, value); }
        catch (JSException) { }
    }

    public async Task RemoveAsync(string key)
    {
        try { await js.InvokeVoidAsync("localStorage.removeItem", key); }
        catch (JSException) { }
    }
}

/// <summary>ヒロインモードの好感度と、最後に選んだ女の子を覚えておく。</summary>
public sealed class AffectionStore(IKeyValueStorage storage)
{
    private const string KeyPrefix = "mahjong.affection.";
    private const string SelectedKey = "mahjong.heroine.selected";

    private readonly Dictionary<string, int> _hearts = new();
    private bool _loaded;

    /// <summary>最後に選んだ女の子の ID。</summary>
    public string? SelectedId { get; private set; }

    /// <summary>保存してある好感度を読み込む(2 回目以降は何もしない)。</summary>
    public async Task LoadAsync()
    {
        if (_loaded) return;
        foreach (var h in HeroineCatalog.All)
        {
            _hearts[h.Id] = int.TryParse(await storage.GetAsync(KeyPrefix + h.Id), out int n)
                ? Math.Clamp(n, 0, Heroine.MaxHearts)
                : 0;
        }
        SelectedId = HeroineCatalog.Find(await storage.GetAsync(SelectedKey))?.Id;
        _loaded = true;
    }

    /// <summary>今のハートの数(0〜5)。</summary>
    public int GetHearts(string heroineId) => _hearts.GetValueOrDefault(heroineId);

    public async Task SelectAsync(string heroineId)
    {
        SelectedId = heroineId;
        await storage.SetAsync(SelectedKey, heroineId);
    }

    /// <summary>ハートを 1 つ増やす。最大のときは増やさず false を返す。</summary>
    public async Task<bool> AddHeartAsync(string heroineId)
    {
        int now = GetHearts(heroineId);
        if (now >= Heroine.MaxHearts) return false;
        _hearts[heroineId] = now + 1;
        await storage.SetAsync(KeyPrefix + heroineId, (now + 1).ToString());
        return true;
    }

    /// <summary>この端末の好感度をすべて 0 に戻す。</summary>
    public async Task ResetAsync()
    {
        foreach (var h in HeroineCatalog.All)
        {
            _hearts[h.Id] = 0;
            await storage.RemoveAsync(KeyPrefix + h.Id);
        }
    }

    /// <summary>自分(席 0)が和了した局か(ダブロンで他家と同時の場合も含む)。</summary>
    public static bool IsHumanWin(RoundResult result) => result.Wins.Any(w => w.Winner == 0);
}
