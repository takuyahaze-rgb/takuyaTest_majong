using System.Collections.Specialized;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Mahjong.Web.Game;

/// <summary>
/// 管理者が発行した URL 1 つ。遊ぶ人には ?t={Id} だけを送り、設定(遊べるモード・CPU の強さなど)はここに持つ。
/// </summary>
/// <param name="Id">URL の t= に入れる ID(英小文字と数字 10 文字)。</param>
/// <param name="CreatedAt">発行した日時。</param>
/// <param name="Enabled">有効か(無効にすると、その URL では遊べない)。</param>
/// <param name="Query">設定(URL の ? より後ろと同じ形。例: modes=normal,heroine&amp;cpu=153&amp;seed=42)。</param>
public sealed record ShareLink(string Id, DateTimeOffset CreatedAt, bool Enabled, string Query);

/// <summary>発行した URL の一覧(wwwroot/links.json)。誰に送ったかのメモは公開されるため入れず、管理者の端末にだけ保存する。</summary>
public sealed record ShareLinkList(IReadOnlyList<ShareLink> Links)
{
    public static ShareLinkList Empty { get; } = new([]);

    public ShareLink? Find(string? id) => Links.FirstOrDefault(l => l.Id == id);

    public ShareLinkList Add(ShareLink link) => new([.. Links, link]);

    /// <summary>その URL の有効・無効を変える。</summary>
    public ShareLinkList SetEnabled(string id, bool enabled) =>
        new(Links.Select(l => l.Id == id ? l with { Enabled = enabled } : l).ToArray());

    /// <summary>その URL の設定をまるごと置き換える(管理者画面で、発行したあとに変えた設定を反映するとき)。</summary>
    public ShareLinkList SetQuery(string id, string query) =>
        new(Links.Select(l => l.Id == id ? l with { Query = query } : l).ToArray());

    /// <summary>その URL のモード選択画面に「リアルで麻雀大会を主催する」を出すかを変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetMeetup(string id, bool on) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithMeetup(l, on) : l).ToArray());

    /// <summary>その URL で解放する(遊べる)女の子を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetHeroines(string id, IEnumerable<string> heroineIds) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithHeroines(l, heroineIds) : l).ToArray());

    /// <summary>その URL で告白済みにする女の子を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetConfessed(string id, IEnumerable<string> heroineIds) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithConfessed(l, heroineIds) : l).ToArray());

    /// <summary>その URL の掛け声の声を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetVoice(string id, VoiceStyle voice) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithVoice(l, voice) : l).ToArray());

    /// <summary>その URL の、その場面の BGM を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetBgm(string id, BgmScene scene, BgmTrack bgm) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithBgm(l, scene, bgm) : l).ToArray());

    /// <summary>その URL の役の読み上げの声を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetYakuVoice(string id, VoiceStyle voice) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithYakuVoice(l, voice) : l).ToArray());

    /// <summary>その URL で決める好感度を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetHearts(string id, IReadOnlyDictionary<string, int> hearts) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithHearts(l, hearts) : l).ToArray());

    /// <summary>その URL で使う女の子の声を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetHeroineVoices(string id, IReadOnlyDictionary<string, HeroineVoice> voices) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithHeroineVoices(l, voices) : l).ToArray());

    /// <summary>その URL で使う女の子ごとの告白の場面の BGM を変える(ほかの設定はそのまま)。</summary>
    public ShareLinkList SetLoveBgms(string id, IReadOnlyDictionary<string, BgmTrack> bgms) =>
        new(Links.Select(l => l.Id == id ? ShareLinks.WithLoveBgms(l, bgms) : l).ToArray());
}

/// <summary>開いた URL を確かめた結果。</summary>
public enum LinkStatus
{
    /// <summary>有効な URL。</summary>
    Valid,

    /// <summary>t= が無い(ID の付いていない、前の形の URL)。</summary>
    Missing,

    /// <summary>一覧に無い ID。</summary>
    NotFound,

    /// <summary>無効にされた URL。</summary>
    Disabled,

    /// <summary>一覧を読み込めなかった(通信できないなど)。</summary>
    LoadFailed,
}

public static class ShareLinks
{
    /// <summary>公開している一覧のファイル(アプリの基準 URL からの相対パス)。</summary>
    public const string PublishedPath = "links.json";

    /// <summary>リポジトリの中の一覧のファイル。</summary>
    public const string RepositoryPath = "src/Mahjong.Web/wwwroot/links.json";

    /// <summary>URL を開いたあと、遊べるかの判定に使わず、開いた URL の値をそのまま使うもの(設定は一覧の値を使う)。</summary>
    private static readonly string[] PassThroughKeys = ["t", "room", "server", "heroine", "start", "auto"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>新しい ID(英小文字と数字 10 文字。推測されにくいよう暗号用の乱数で作る)。</summary>
    public static string NewId()
    {
        const string chars = "abcdefghijkmnpqrstuvwxyz23456789";   // 見間違えやすい l・o・0・1 は使わない
        return string.Create(10, 0, (span, _) =>
        {
            for (int i = 0; i < span.Length; i++) span[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];
        });
    }

    /// <summary>遊ぶ人に送る URL。</summary>
    public static string Url(string baseUri, string id) => $"{baseUri}?t={id}";

    /// <summary>管理者画面で作った URL(<see cref="GameModes.ShareUrl"/>)から、設定の部分(? より後ろ)を取り出す。</summary>
    public static string QueryOf(string url)
    {
        int q = url.IndexOf('?');
        return q < 0 ? "" : url[(q + 1)..];
    }

    /// <summary>
    /// ID の付いた URL が必要か。手元の開発サーバー(localhost)では、確かめやすいよう前の形の URL(?mode=… など)でも遊べる。
    /// </summary>
    public static bool RequiresLink(string baseUri) =>
        Uri.TryCreate(baseUri, UriKind.Absolute, out var u) && !u.IsLoopback;

    /// <summary>開いた URL の t= を一覧で確かめる。</summary>
    public static LinkStatus Check(ShareLinkList? list, string? id, out ShareLink? link)
    {
        link = null;
        if (string.IsNullOrWhiteSpace(id)) return LinkStatus.Missing;
        if (list is null) return LinkStatus.LoadFailed;
        link = list.Find(id.Trim());
        if (link is null) return LinkStatus.NotFound;
        return link.Enabled ? LinkStatus.Valid : LinkStatus.Disabled;
    }

    /// <summary>遊べないときに出す言葉。</summary>
    public static string Message(LinkStatus status) => status switch
    {
        LinkStatus.Missing => "この URL は使えません。管理者から届いた URL を開いてください。",
        LinkStatus.NotFound => "この URL は見つかりません。届いた URL をもう一度確かめてください(発行したばかりなら、数分たってから開き直してください)。",
        LinkStatus.Disabled => "この URL は使えなくなりました。",
        LinkStatus.LoadFailed => "URL を確かめられませんでした。通信できるか確かめて、読み込み直してください。",
        _ => "",
    };

    /// <summary>
    /// 遊ぶときに使う値。設定(モード・CPU の強さ・雀卓・オート・シード)は一覧の値を使い、
    /// 開いた URL で変えられないようにする。部屋番号などは開いた URL の値を使う。
    /// 選んだモード(mode=)は遊べるモードと混ざらないよう入れない(開いた URL から別に読む)。
    /// </summary>
    public static NameValueCollection Merge(NameValueCollection opened, ShareLink link)
    {
        var result = HttpUtility.ParseQueryString(link.Query);
        foreach (string key in PassThroughKeys)
        {
            if (opened[key] is { } value) result[key] = value;
        }
        return result;
    }

    /// <summary>設定の中の遊べるモード(一覧の画面に出す)。</summary>
    public static IReadOnlyList<GameMode> ModesOf(ShareLink link)
    {
        var q = HttpUtility.ParseQueryString(link.Query);
        return GameModes.ParseAllowed(q["modes"], q["mode"]);
    }

    /// <summary>設定の中のシード(無ければ null)。</summary>
    public static int? SeedOf(ShareLink link) =>
        int.TryParse(HttpUtility.ParseQueryString(link.Query)["seed"], out int s) ? s : null;

    /// <summary>設定の中の、解放する(遊べる)女の子(heroines= が無ければ全員)。</summary>
    public static IReadOnlyList<string> HeroinesOf(ShareLink link) =>
        GameModes.ParseHeroines(HttpUtility.ParseQueryString(link.Query)["heroines"]).Select(h => h.Id).ToArray();

    /// <summary>設定の中で、モード選択画面に「リアルで麻雀大会を主催する」を出すか。</summary>
    public static bool MeetupOf(ShareLink link) =>
        GameModes.ParseMeetup(HttpUtility.ParseQueryString(link.Query)[GameModes.MeetupKey]);

    /// <summary>「リアルで麻雀大会を主催する」を出すかだけを変えた URL(出さないなら meetup= を外す。ほかの設定はそのまま)。</summary>
    public static ShareLink WithMeetup(ShareLink link, bool on) => WithSetting(link, GameModes.MeetupKey, on ? "1" : "");

    /// <summary>解放する女の子だけを変えた URL(全員なら heroines= を外す。ほかの設定は並びも含めてそのまま)。</summary>
    public static ShareLink WithHeroines(ShareLink link, IEnumerable<string> heroineIds) =>
        WithSetting(link, "heroines", GameModes.ToHeroinesQuery(heroineIds));

    /// <summary>設定の中の、告白済みにする女の子。</summary>
    public static IReadOnlyList<string> ConfessedOf(ShareLink link) =>
        GameModes.ParseConfessed(HttpUtility.ParseQueryString(link.Query)["confessed"]);

    /// <summary>告白済みにする女の子だけを変えた URL(ほかの設定は並びも含めてそのまま)。</summary>
    public static ShareLink WithConfessed(ShareLink link, IEnumerable<string> heroineIds) =>
        WithSetting(link, "confessed", GameModes.ToConfessedQuery(heroineIds));

    /// <summary>設定の中の、女の子ごとの好感度(決めていない子は入らない)。</summary>
    public static IReadOnlyDictionary<string, int> HeartsOf(ShareLink link) =>
        GameModes.ParseHearts(HttpUtility.ParseQueryString(link.Query)["hearts"]);

    /// <summary>好感度だけを変えた URL。</summary>
    public static ShareLink WithHearts(ShareLink link, IReadOnlyDictionary<string, int> hearts) =>
        WithSetting(link, "hearts", GameModes.ToHeartsQuery(hearts));

    /// <summary>設定の中の掛け声の声。</summary>
    public static VoiceStyle VoiceOf(ShareLink link) => VoiceSettings.Parse(HttpUtility.ParseQueryString(link.Query)["voice"]);

    /// <summary>掛け声の声だけを変えた URL(標準なら設定から外す)。役の読み上げの声は変えない。</summary>
    public static ShareLink WithVoice(ShareLink link, VoiceStyle voice)
    {
        var yaku = YakuVoiceOf(link);
        var changed = WithSetting(link, "voice", VoiceSettings.IsDefault(voice) ? "" : voice.Id);
        return WithYakuVoice(changed, yaku);
    }

    /// <summary>設定の中の、役の読み上げの声(yvoice= が無ければ掛け声と同じ声)。</summary>
    public static VoiceStyle YakuVoiceOf(ShareLink link)
    {
        var q = HttpUtility.ParseQueryString(link.Query);
        return VoiceSettings.ParseYaku(q["yvoice"], VoiceSettings.Parse(q["voice"]));
    }

    /// <summary>役の読み上げの声だけを変えた URL(掛け声と同じ声なら yvoice= を外す)。</summary>
    public static ShareLink WithYakuVoice(ShareLink link, VoiceStyle yakuVoice) =>
        WithSetting(link, "yvoice", yakuVoice.Id == VoiceOf(link).Id ? "" : yakuVoice.Id);

    /// <summary>設定の中の雀卓(table= が無ければ既定の卓)。</summary>
    public static TableStyle TableOf(ShareLink link) => TableSettings.Parse(HttpUtility.ParseQueryString(link.Query)["table"]);

    /// <summary>設定の中の、その場面の BGM(付いていなければ既定の曲)。</summary>
    public static BgmTrack BgmOf(ShareLink link, BgmScene scene) =>
        BgmSettings.Parse(scene, HttpUtility.ParseQueryString(link.Query)[BgmSettings.Info(scene).Key]);

    /// <summary>その場面の BGM だけを変えた URL(既定の曲なら設定から外す)。</summary>
    public static ShareLink WithBgm(ShareLink link, BgmScene scene, BgmTrack bgm) =>
        WithSetting(link, BgmSettings.Info(scene).Key, BgmSettings.ToQueryValue(scene, bgm) ?? "");

    /// <summary>設定の中の、女の子ごとの声(標準の子は入らない)。</summary>
    public static IReadOnlyDictionary<string, HeroineVoice> HeroineVoicesOf(ShareLink link) =>
        HeroineVoices.Parse(HttpUtility.ParseQueryString(link.Query)["hvoice"]);

    /// <summary>女の子の声だけを変えた URL(どの子も標準なら設定から外す)。</summary>
    public static ShareLink WithHeroineVoices(ShareLink link, IReadOnlyDictionary<string, HeroineVoice> voices) =>
        WithSetting(link, "hvoice", HeroineVoices.ToQuery(voices));

    /// <summary>設定の中の、女の子ごとの告白の場面の BGM(すべての子が入る。書いていない子は既定の曲)。</summary>
    public static IReadOnlyDictionary<string, BgmTrack> LoveBgmsOf(ShareLink link) =>
        LoveBgm.Parse(HttpUtility.ParseQueryString(link.Query)[LoveBgm.Key]);

    /// <summary>告白の場面の BGM だけを変えた URL(どの子も既定の曲なら設定から外す)。</summary>
    public static ShareLink WithLoveBgms(ShareLink link, IReadOnlyDictionary<string, BgmTrack> bgms) =>
        WithSetting(link, LoveBgm.Key, LoveBgm.ToQuery(bgms));

    /// <summary>設定の 1 つ(key=…)だけを置き換える。値が空なら外す。ほかの設定は並びも含めてそのまま。</summary>
    private static ShareLink WithSetting(ShareLink link, string key, string value)
    {
        var parts = link.Query.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (value.Length > 0) parts.Add($"{key}={value}");
        return link with { Query = string.Join("&", parts) };
    }

    public static string ToJson(ShareLinkList list) => JsonSerializer.Serialize(list, JsonOptions) + "\n";

    /// <summary>一覧のファイルを読む。読めなければ null。</summary>
    public static ShareLinkList? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var list = JsonSerializer.Deserialize<ShareLinkList>(json, JsonOptions);
            return list?.Links is null ? null : list;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>公開している一覧を読む(GitHub Pages は 10 分ほど覚えておくので、毎回読み直させる)。読めなければ null。</summary>
    public static async Task<ShareLinkList?> LoadPublishedAsync(HttpClient http)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{PublishedPath}?v={DateTime.UtcNow.Ticks}");
            request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode) return null;
            return FromJson(await response.Content.ReadAsStringAsync());
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (TaskCanceledException)
        {
            return null;
        }
    }
}

/// <summary>
/// 誰に送ったかのメモ。リポジトリは公開なので一覧のファイルには書かず、管理者の端末(ブラウザ)にだけ保存する。
/// </summary>
public sealed class LinkMemoStore(IKeyValueStorage storage)
{
    private const string Key = "mahjong.links.memo";
    private Dictionary<string, string> _memos = new();
    private bool _loaded;

    public async Task LoadAsync()
    {
        if (_loaded) return;
        _memos = Parse(await storage.GetAsync(Key)) ?? new();
        _loaded = true;
    }

    public string Get(string id) => _memos.GetValueOrDefault(id, "");

    public async Task SetAsync(string id, string memo)
    {
        memo = memo.Trim();
        if (memo.Length == 0) _memos.Remove(id);
        else _memos[id] = memo;
        await storage.SetAsync(Key, Export());
    }

    /// <summary>別の端末に移すため、メモを文字にする。</summary>
    public string Export() => JsonSerializer.Serialize(_memos, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>書き出したメモを読み込む(同じ URL のメモは上書きする)。読めない文字なら false。</summary>
    public async Task<bool> ImportAsync(string text)
    {
        if (Parse(text) is not { } memos) return false;
        foreach (var (id, memo) in memos) _memos[id] = memo;
        await storage.SetAsync(Key, Export());
        return true;
    }

    private static Dictionary<string, string>? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json); }
        catch (JsonException) { return null; }
    }
}

/// <summary>
/// 一覧のファイルを GitHub のリポジトリで直接書き換える(GitHub の API。サーバーは使わない)。
/// 書き換えると GitHub Actions が GitHub Pages に公開し直すので、数分で遊ぶ人に反映される。
/// 鍵(fine-grained personal access token。このリポジトリの Contents を読み書きできるもの)は管理者の端末にだけ保存する。
/// </summary>
public sealed class GitHubLinkRepository(IKeyValueStorage storage, IConfiguration config)
{
    private const string TokenKey = "mahjong.links.githubToken";
    private readonly HttpClient _http = new() { BaseAddress = new Uri("https://api.github.com/") };

    /// <summary>リポジトリ(所有者/名前)。wwwroot/appsettings.json の GitHubRepo。</summary>
    public string Repository => config["GitHubRepo"] ?? "";

    public string Branch => config["GitHubBranch"] ?? "main";

    public string? Token { get; private set; }

    public bool HasToken => !string.IsNullOrEmpty(Token);

    public async Task LoadAsync() => Token ??= await storage.GetAsync(TokenKey);

    /// <summary>
    /// 鍵を設定する(null なら消す)。この端末に保存できたかを返す
    /// (プライベートブラウズや「閉じたらサイトのデータを消す」設定では保存されず、次に開いたときに消えている)。
    /// </summary>
    public async Task<bool> SetTokenAsync(string? token)
    {
        Token = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
        if (Token is null) { await storage.RemoveAsync(TokenKey); return true; }
        await storage.SetAsync(TokenKey, Token);
        return await storage.GetAsync(TokenKey) == Token;
    }

    /// <summary>
    /// リポジトリにある今の一覧と、書き換えに使う版の印(sha)。
    /// links.json はリポジトリに必ずあるので、見つからない(404)ときは鍵でこのリポジトリを読めないとみなして失敗にする
    /// (空の一覧として扱うと、URL 管理画面で発行した URL が消えたように見えるため)。
    /// GitHub は書き換えた直後にしばらく古い中身を返すことがあるので、自分が書き換える前の版が返ってきたら、
    /// 自分が書き換えた後の一覧を使う(続けて操作しても「ぶつかりました」にならないように)。
    /// </summary>
    public Task<(ShareLinkList List, string? Sha)> GetAsync() => GuardAsync(async () =>
    {
        using var request = NewRequest(HttpMethod.Get, $"{ContentsUrl}?ref={Branch}&v={DateTime.UtcNow.Ticks}");
        using var response = await _http.SendAsync(request);
        await EnsureSuccessAsync(response);
        var file = await response.Content.ReadFromJsonAsync<ContentFile>() ?? throw new GitHubException("GitHub から一覧を読めませんでした。");
        if (_lastWrite is { } w && file.Sha == w.PreviousSha) return (w.List, w.Sha);
        string json = Encoding.UTF8.GetString(Convert.FromBase64String(file.Content ?? ""));
        return (ShareLinks.FromJson(json) ?? throw new GitHubException("links.json の中身が壊れています。"), file.Sha);
    });

    /// <summary>
    /// 一覧を読み直して <paramref name="change"/> を当て、書き戻す(ほかの端末で同時に変えても消さないよう、毎回読み直す)。
    /// ぶつかったら 1 回だけ読み直してやり直す。
    /// </summary>
    public Task<ShareLinkList> UpdateAsync(Func<ShareLinkList, ShareLinkList> change, string message) => GuardAsync(async () =>
    {
        for (int attempt = 0; ; attempt++)
        {
            var (list, sha) = await GetAsync();
            var updated = change(list);
            var body = new
            {
                message,
                content = Convert.ToBase64String(Encoding.UTF8.GetBytes(ShareLinks.ToJson(updated))),
                branch = Branch,
                sha,
            };
            using var request = NewRequest(HttpMethod.Put, ContentsUrl);
            request.Content = JsonContent.Create(body, options: new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
            using var response = await _http.SendAsync(request);
            if (IsConflict(response) && attempt == 0)
            {
                _lastWrite = null;   // 覚えていた版が古かった
                await Task.Delay(1500);
                continue;
            }
            await EnsureSuccessAsync(response);
            var result = await response.Content.ReadFromJsonAsync<WriteResult>();
            _lastWrite = result?.Content?.Sha is { } newSha ? new LastWrite(sha, newSha, updated) : null;
            return updated;
        }
    });

    /// <summary>自分が最後に書き換えた版(書き換える前の版の印・後の版の印・後の一覧)。</summary>
    private LastWrite? _lastWrite;

    private sealed record LastWrite(string? PreviousSha, string Sha, ShareLinkList List);

    private sealed record WriteResult(ContentFile? Content);

    private static bool IsConflict(HttpResponseMessage response) => (int)response.StatusCode is 409 or 422;

    /// <summary>通信の失敗・思わぬ返事を、画面に出せる言葉にする。</summary>
    private static async Task<T> GuardAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (GitHubException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw new GitHubException("GitHub につながりませんでした。通信を確かめてください。");
        }
        catch (TaskCanceledException)
        {
            throw new GitHubException("GitHub からの返事がありませんでした。もう一度お試しください。");
        }
        catch (Exception ex) when (ex is JsonException or FormatException or NotSupportedException)
        {
            throw new GitHubException("GitHub から思わぬ返事が来ました。もう一度お試しください。");
        }
    }

    private string ContentsUrl => $"repos/{Repository}/contents/{ShareLinks.RepositoryPath}";

    private HttpRequestMessage NewRequest(HttpMethod method, string url)
    {
        if (!HasToken) throw new GitHubException("GitHub の鍵が設定されていません。");
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        return request;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return;
        string detail = await response.Content.ReadAsStringAsync();
        throw new GitHubException((int)response.StatusCode switch
        {
            401 => "GitHub の鍵が正しくないか、期限が切れています。鍵を設定し直してください。",
            403 or 404 => "この鍵では書き換えられません。鍵の「Repository access」と「Contents: Read and write」を確かめてください。",
            409 or 422 => "ほかの変更とぶつかりました。読み込み直してから、もう一度お試しください。",
            _ => $"GitHub への保存に失敗しました({(int)response.StatusCode})。{detail[..Math.Min(detail.Length, 200)]}",
        });
    }

    private sealed record ContentFile(string? Content, string? Sha);
}

/// <summary>GitHub とのやりとりで失敗した(画面にそのまま出す言葉を持つ)。</summary>
public sealed class GitHubException(string message) : Exception(message);
