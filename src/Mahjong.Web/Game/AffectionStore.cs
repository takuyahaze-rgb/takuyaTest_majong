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

/// <summary>ヒロインモードの好感度・告白されたか・最後に選んだ女の子を覚えておく。</summary>
public sealed class AffectionStore(IKeyValueStorage storage)
{
    private const string KeyPrefix = "mahjong.affection.";
    private const string ConfessedPrefix = "mahjong.confessed.";
    private const string IconGiftPrefix = "mahjong.icongift.";   // 「アイコンを手に入れた!」を知らせた子("1")
    private const string SelectedKey = "mahjong.heroine.selected";
    private const string OwnerHeroinesKey = "mahjong.heroines.owner";

    private readonly Dictionary<string, int> _hearts = new();
    private readonly HashSet<string> _confessed = new();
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
            if (await storage.GetAsync(ConfessedPrefix + h.Id) == "1") _confessed.Add(h.Id);
            if (await storage.GetAsync(IconGiftPrefix + h.Id) == "1") _iconGifted.Add(h.Id);
        }
        SelectedId = HeroineCatalog.Find(await storage.GetAsync(SelectedKey))?.Id;
        HeroineOverride = ParseIds(await storage.GetAsync(OwnerHeroinesKey));
        _loaded = true;
    }

    /// <summary>
    /// 管理者が対局中の詳細設定で決めた、この端末で出てくるヒロインの ID(紹介の順。null は URL の設定 heroines= のまま)。
    /// </summary>
    public IReadOnlyList<string>? HeroineOverride { get; private set; }

    /// <summary>この端末で出てくるヒロインを決める(null・空で URL の設定に戻す。知らない ID は捨てる)。</summary>
    public async Task SetHeroineOverrideAsync(IEnumerable<string>? heroineIds)
    {
        HeroineOverride = ParseIds(heroineIds is null ? null : string.Join(",", heroineIds));
        if (HeroineOverride is null) await storage.RemoveAsync(OwnerHeroinesKey);
        else await storage.SetAsync(OwnerHeroinesKey, string.Join(",", HeroineOverride));
    }

    /// <summary>出てくるヒロイン(管理者が決めていればそれ、無ければ <paramref name="byUrl"/>)。</summary>
    public IReadOnlyList<Heroine> HeroinesOn(IReadOnlyList<Heroine> byUrl) =>
        HeroineOverride is { } ids ? HeroineCatalog.All.Where(h => ids.Contains(h.Id)).ToArray() : byUrl;

    private static IReadOnlyList<string>? ParseIds(string? text)
    {
        var set = (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
        var ids = HeroineCatalog.All.Where(h => set.Contains(h.Id)).Select(h => h.Id).ToArray();
        return ids.Length > 0 ? ids : null;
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

    /// <summary>ハートの数を直接決める(管理者画面用)。0〜5 に収める。</summary>
    public async Task SetHeartsAsync(string heroineId, int hearts)
    {
        hearts = Math.Clamp(hearts, 0, Heroine.MaxHearts);
        _hearts[heroineId] = hearts;
        if (hearts == 0) await storage.RemoveAsync(KeyPrefix + heroineId);
        else await storage.SetAsync(KeyPrefix + heroineId, hearts.ToString());
    }

    /// <summary>
    /// 告白済みか。この端末で告白された子と、管理者が URL の設定(confessed=…)で告白済みにした子。
    /// </summary>
    public bool IsConfessed(string heroineId) => _confessed.Contains(heroineId) || _granted.Contains(heroineId);

    /// <summary>
    /// キャラクタースタンプと挿絵(アルバム)を開放しているか。告白されたか、ハートが最大(★5)なら開放する
    /// (管理者がハートを一気に 5 にしたときも、告白の場面を待たずに使える)。
    /// </summary>
    public bool HasRewards(string heroineId) => IsConfessed(heroineId) || GetHearts(heroineId) >= Heroine.MaxHearts;

    private readonly HashSet<string> _iconGifted = new();

    /// <summary>その子の「アイコンを手に入れた!」をもう知らせたか。</summary>
    public bool IsIconGifted(string heroineId) => _iconGifted.Contains(heroineId);

    /// <summary>その子の「アイコンを手に入れた!」を知らせたことを覚えておく(次からは知らせない)。</summary>
    public async Task MarkIconGiftedAsync(string heroineId)
    {
        if (!_iconGifted.Add(heroineId)) return;
        await storage.SetAsync(IconGiftPrefix + heroineId, "1");
    }

    /// <summary>この端末で告白されたか(管理者画面の「この端末の好感度」に出す)。</summary>
    public bool IsConfessedOnDevice(string heroineId) => _confessed.Contains(heroineId);

    /// <summary>管理者が URL の設定で告白済みにした子(端末には保存しない。URL から外せば告白前に戻る)。</summary>
    private readonly HashSet<string> _granted = new();

    private const string UrlHeartsPrefix = "mahjong.affection.url.";

    /// <summary>
    /// 管理者が URL の設定(hearts=…)で決めた好感度を、この端末に入れる。
    /// 管理者が値を変えたとき(と、初めて開いたとき)だけ 1 回入れ、そのあとは遊んだ分だけ増える
    /// (毎回入れ直すと、和了して増えた分が開き直すたびに戻ってしまうため)。
    /// どの値を入れたかは、URL の ID と一緒に覚えておく(<paramref name="linkKey"/>)。
    /// </summary>
    public async Task ApplyUrlHeartsAsync(string linkKey, IReadOnlyDictionary<string, int> hearts)
    {
        var byHeroine = new Dictionary<string, int>();
        foreach (var (id, n) in hearts)
            if (HeroineCatalog.Find(id) is { } h) byHeroine[h.Id] = n;

        foreach (var h in HeroineCatalog.All)
        {
            string? applied = await storage.GetAsync(UrlHeartsPrefix + h.Id);
            if (!byHeroine.TryGetValue(h.Id, out int n))
            {
                // この URL で決めるのをやめた(「変えない」に戻した)ら、入れた印を消す。
                // 消しておかないと、あとで同じ数に決め直したときに入らない
                if (applied?.StartsWith(linkKey + ":") == true) await storage.RemoveAsync(UrlHeartsPrefix + h.Id);
                continue;
            }
            string marker = $"{linkKey}:{n}";
            if (applied != marker)
            {
                await SetHeartsAsync(h.Id, n);
                await storage.SetAsync(UrlHeartsPrefix + h.Id, marker);
            }
            // URL でハートを最大より少なくした子に、前にこの端末で告白された印が残っていたら消す
            // (遊んで告白されるのはハートが最大のときだけなので、ハートが足りないのに告白済みなのは前の印の残り)。
            // すでにこの URL を開いた端末にも効くよう、入れ直さなかったときも確かめる
            if (n < Heroine.MaxHearts && GetHearts(h.Id) < Heroine.MaxHearts && IsConfessedOnDevice(h.Id))
                await ResetConfessionAsync(h.Id);
        }
    }

    /// <summary>開いた URL の設定で告白済みにする子を決める。</summary>
    public void SetGranted(IEnumerable<string> heroineIds)
    {
        _granted.Clear();
        foreach (var id in heroineIds) if (HeroineCatalog.Find(id) is { } h) _granted.Add(h.Id);
    }

    /// <summary>
    /// 自分が和了した局で、告白の場面を出すべきか。
    /// ハートが最大になっていて、まだ告白されていないとき(管理者画面でハートを 5 にした場合も含む)。
    /// </summary>
    public bool ShouldConfess(string heroineId) => GetHearts(heroineId) >= Heroine.MaxHearts && !IsConfessed(heroineId);

    /// <summary>告白された(特別な画像が手に入った)ことを保存する。</summary>
    public async Task ConfessAsync(string heroineId)
    {
        _confessed.Add(heroineId);
        await storage.SetAsync(ConfessedPrefix + heroineId, "1");
    }

    /// <summary>告白を「まだ」に戻す(管理者画面用)。</summary>
    public async Task ResetConfessionAsync(string heroineId)
    {
        _confessed.Remove(heroineId);
        await storage.RemoveAsync(ConfessedPrefix + heroineId);
    }

    /// <summary>この端末の好感度と告白をすべて最初に戻す。</summary>
    public async Task ResetAsync()
    {
        foreach (var h in HeroineCatalog.All)
        {
            await SetHeartsAsync(h.Id, 0);
            await ResetConfessionAsync(h.Id);
            await storage.RemoveAsync(UrlHeartsPrefix + h.Id);   // 次に開いたとき、URL の好感度をもう一度入れる
        }
    }

    /// <summary>自分(席 0)が和了した局か(ダブロンで他家と同時の場合も含む)。</summary>
    public static bool IsHumanWin(RoundResult result) => result.Wins.Any(w => w.Winner == 0);
}
