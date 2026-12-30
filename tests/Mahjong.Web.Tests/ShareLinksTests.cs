using System.Web;
using Mahjong.Web.Game;

namespace Mahjong.Web.Tests;

/// <summary>管理者が発行した URL(?t=ID)の一覧と、開いたときの確かめ方。</summary>
public class ShareLinksTests
{
    private const string BaseUri = "https://example.com/app/";

    private sealed class MemoryStorage : IKeyValueStorage
    {
        public Dictionary<string, string> Data { get; } = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(Data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { Data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { Data.Remove(key); return Task.CompletedTask; }
    }

    private static readonly ShareLink Link = new("abc234defg", new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.FromHours(9)), true,
        "modes=normal,heroine&cpu=153&seed=42");

    [Fact]
    public void IDは英小文字と数字10文字で毎回ちがう()
    {
        var ids = Enumerable.Range(0, 200).Select(_ => ShareLinks.NewId()).ToList();
        Assert.All(ids, id => Assert.Matches("^[a-z2-9]{10}$", id));
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(BaseUri + "?t=abc234defg", ShareLinks.Url(BaseUri, "abc234defg"));
    }

    [Fact]
    public void 有効な一覧のIDだけ遊べる()
    {
        var list = ShareLinkList.Empty.Add(Link).Add(Link with { Id = "zzzzzzzzzz", Enabled = false });
        Assert.Equal(LinkStatus.Valid, ShareLinks.Check(list, "abc234defg", out var found));
        Assert.Equal(Link, found);
        Assert.Equal(LinkStatus.Disabled, ShareLinks.Check(list, "zzzzzzzzzz", out _));
        Assert.Equal(LinkStatus.NotFound, ShareLinks.Check(list, "xxxxxxxxxx", out _));
        Assert.Equal(LinkStatus.Missing, ShareLinks.Check(list, null, out _));   // 前の形の URL(t= なし)
        Assert.Equal(LinkStatus.LoadFailed, ShareLinks.Check(null, "abc234defg", out _));
        Assert.All(Enum.GetValues<LinkStatus>().Where(s => s != LinkStatus.Valid), s => Assert.NotEmpty(ShareLinks.Message(s)));
    }

    [Fact]
    public void 無効にしてから有効に戻せる()
    {
        var list = ShareLinkList.Empty.Add(Link).SetEnabled(Link.Id, false);
        Assert.False(list.Find(Link.Id)!.Enabled);
        Assert.True(list.SetEnabled(Link.Id, true).Find(Link.Id)!.Enabled);
    }

    [Fact]
    public void 設定は一覧の値を使い開いたURLで変えられない()
    {
        var opened = HttpUtility.ParseQueryString("?t=abc234defg&cpu=555&seed=1&modes=battle&mode=heroine&room=1234&start=1");
        var merged = ShareLinks.Merge(opened, Link);
        Assert.Equal("153", merged["cpu"]);
        Assert.Equal("42", merged["seed"]);
        Assert.Equal("normal,heroine", merged["modes"]);
        Assert.Null(merged["mode"]);   // 選んだモードは遊べるモードに混ぜない
        Assert.Equal("1234", merged["room"]);
        Assert.Equal("1", merged["start"]);
        Assert.Equal("abc234defg", merged["t"]);

        // 1 つのモードだけの URL に別のモードを付けて開いても、遊べるモードは変わらない
        var single = Link with { Query = "mode=heroine" };
        var m = ShareLinks.Merge(HttpUtility.ParseQueryString("?t=x&mode=battle"), single);
        Assert.Equal([GameMode.Heroine], GameModes.ParseAllowed(m["modes"], m["mode"]));
    }

    [Fact]
    public void 管理者画面の設定のURLから設定の部分を取り出す()
    {
        string url = GameModes.ShareUrl(BaseUri, [GameMode.Normal, GameMode.Battle], seed: 9);
        Assert.Equal("modes=normal,battle&seed=9", ShareLinks.QueryOf(url));
        Assert.Equal("", ShareLinks.QueryOf(BaseUri));
        var link = Link with { Query = ShareLinks.QueryOf(url) };
        Assert.Equal([GameMode.Normal, GameMode.Battle], ShareLinks.ModesOf(link));
        Assert.Equal(9, ShareLinks.SeedOf(link));
        Assert.Null(ShareLinks.SeedOf(Link with { Query = "" }));
        Assert.Equal([GameMode.Normal], ShareLinks.ModesOf(Link with { Query = "" }));
    }

    [Fact]
    public void 一覧のファイルを書いて読める_メモは入れない()
    {
        var list = ShareLinkList.Empty.Add(Link);
        string json = ShareLinks.ToJson(list);
        Assert.Contains("\"links\"", json);
        Assert.Contains("\"id\": \"abc234defg\"", json);
        Assert.Contains("modes=normal,heroine&cpu=153&seed=42", json);   // & をエスケープしない(読みやすくする)
        Assert.DoesNotContain("memo", json, StringComparison.OrdinalIgnoreCase);
        var read = ShareLinks.FromJson(json)!;
        Assert.Equal(Link, read.Links.Single());
        Assert.Empty(ShareLinks.FromJson("{\n  \"links\": []\n}\n")!.Links);
        Assert.Null(ShareLinks.FromJson("壊れた文字"));
        Assert.Null(ShareLinks.FromJson(""));
    }

    [Fact]
    public void 公開しているlinks_jsonは空の一覧として読める()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot", "links.json");
        Assert.NotNull(ShareLinks.FromJson(File.ReadAllText(path)));
    }

    [Theory]
    [InlineData("https://takuyahaze-rgb.github.io/takuyaTest_majong/", true)]
    [InlineData("http://localhost:5000/", false)]
    [InlineData("http://127.0.0.1:5000/", false)]
    public void 手元の開発サーバーでは前の形のURLでも遊べる(string baseUri, bool requires)
    {
        Assert.Equal(requires, ShareLinks.RequiresLink(baseUri));
    }

    [Fact]
    public async Task メモはこの端末に保存して書き出し読み込みできる()
    {
        var storage = new MemoryStorage();
        var memos = new LinkMemoStore(storage);
        await memos.LoadAsync();
        await memos.SetAsync("abc234defg", "  田中さん(LINE)  ");
        Assert.Equal("田中さん(LINE)", memos.Get("abc234defg"));
        Assert.Equal("", memos.Get("other"));

        // 別の端末(別の保存場所)に移す
        var other = new LinkMemoStore(new MemoryStorage());
        await other.LoadAsync();
        Assert.True(await other.ImportAsync(memos.Export()));
        Assert.Equal("田中さん(LINE)", other.Get("abc234defg"));
        Assert.False(await other.ImportAsync("壊れた文字"));

        // 読み込み直しても残っていて、空にすると消える
        var again = new LinkMemoStore(storage);
        await again.LoadAsync();
        Assert.Equal("田中さん(LINE)", again.Get("abc234defg"));
        await again.SetAsync("abc234defg", "");
        Assert.DoesNotContain("abc234defg", storage.Data.Values.Single());
    }
}

/// <summary>掛け声の声の選び方。</summary>
public class VoiceSettingsTests
{
    private const string BaseUri = "https://example.com/app/";

    [Fact]
    public void 声はURLの設定で選び既定のずんだもんなら付けない()
    {
        var zundamon = VoiceSettings.Parse("zundamon");
        var standard = VoiceSettings.Parse("standard");
        Assert.Equal("ずんだもん", zundamon.Name);
        Assert.Equal("VOICEVOX:ずんだもん", zundamon.Credit);
        // オリジナルの声(ずんだもん)が既定。指定なし・知らない値もずんだもん
        Assert.Equal(zundamon, VoiceSettings.Default);
        Assert.Equal(zundamon, VoiceSettings.Parse(null));
        Assert.Equal(zundamon, VoiceSettings.Parse("xyz"));
        Assert.Equal(VoiceSettings.Standard, standard);
        Assert.Null(standard.Credit);
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], voice: zundamon));
        Assert.Equal(BaseUri + "?voice=standard", GameModes.ShareUrl(BaseUri, [GameMode.Normal], voice: standard));
        Assert.Equal("sounds/ron.wav", VoiceSettings.SoundOf(standard, "ron"));
        Assert.Equal("sounds/voices/zundamon/ron.wav", VoiceSettings.SoundOf(zundamon, "ron"));
    }

    [Fact]
    public void URL管理で声を変えられる()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,battle");
        var list = ShareLinkList.Empty.Add(link).SetVoice(link.Id, VoiceSettings.Standard);
        Assert.Equal("modes=normal,battle&voice=standard&yvoice=zundamon", list.Find(link.Id)!.Query);   // 役の声はずんだもんのまま
        Assert.Equal("standard", ShareLinks.VoiceOf(list.Find(link.Id)!).Id);
        Assert.Equal("modes=normal,battle", list.SetVoice(link.Id, VoiceSettings.Default).Find(link.Id)!.Query);
    }

    [Fact]
    public void 役の声は掛け声とは別に選べて無ければ掛け声と同じ()
    {
        var zundamon = VoiceSettings.Default;
        var standard = VoiceSettings.Standard;
        // 役だけ標準・掛け声だけ標準・両方標準
        Assert.Equal(BaseUri + "?yvoice=standard", GameModes.ShareUrl(BaseUri, [GameMode.Normal], yakuVoice: standard));
        Assert.Equal(BaseUri + "?voice=standard&yvoice=zundamon", GameModes.ShareUrl(BaseUri, [GameMode.Normal], voice: standard, yakuVoice: zundamon));
        Assert.Equal(BaseUri + "?voice=standard", GameModes.ShareUrl(BaseUri, [GameMode.Normal], voice: standard, yakuVoice: standard));
        Assert.Equal(BaseUri, GameModes.ShareUrl(BaseUri, [GameMode.Normal], voice: zundamon, yakuVoice: zundamon));
        // 読むとき: yvoice= が無い(前に発行した URL)なら掛け声と同じ声
        Assert.Equal(zundamon, VoiceSettings.ParseYaku(null, zundamon));
        Assert.Equal(standard, VoiceSettings.ParseYaku(null, standard));
        Assert.Equal(standard, VoiceSettings.ParseYaku("standard", zundamon));
        Assert.Equal(zundamon, VoiceSettings.ParseYaku("zundamon", standard));
    }

    [Fact]
    public void URL管理で役の声と掛け声を別々に変えられる()
    {
        var link = new ShareLink("abc234defg", DateTimeOffset.Now, true, "modes=normal,battle");
        var list = ShareLinkList.Empty.Add(link);
        Assert.Equal("zundamon", ShareLinks.VoiceOf(link).Id);       // 指定なしは既定のずんだもん
        Assert.Equal("zundamon", ShareLinks.YakuVoiceOf(link).Id);   // 役の声も掛け声と同じ

        // 役の声だけを標準にする
        var yakuStandard = list.SetYakuVoice(link.Id, VoiceSettings.Standard).Find(link.Id)!;
        Assert.Equal("modes=normal,battle&yvoice=standard", yakuStandard.Query);
        Assert.Equal("standard", ShareLinks.YakuVoiceOf(yakuStandard).Id);
        Assert.Equal("zundamon", ShareLinks.VoiceOf(yakuStandard).Id);

        // 掛け声を標準にしても、役の声(ずんだもん)は変わらない
        var callStandard = list.SetVoice(link.Id, VoiceSettings.Standard).Find(link.Id)!;
        Assert.Equal("modes=normal,battle&voice=standard&yvoice=zundamon", callStandard.Query);
        Assert.Equal("zundamon", ShareLinks.YakuVoiceOf(callStandard).Id);

        // 役の声を掛け声と同じにすると yvoice= を外す
        Assert.Equal("modes=normal,battle", ShareLinkList.Empty.Add(yakuStandard)
            .SetYakuVoice(link.Id, VoiceSettings.Default).Find(link.Id)!.Query);
    }

    [Theory]
    [InlineData("battle_start")]
    [InlineData("chi")]
    [InlineData("pon")]
    [InlineData("kan")]
    [InlineData("riichi")]
    [InlineData("ron")]
    [InlineData("tsumo")]
    [InlineData("ryukyoku")]
    public void どの声にも掛け声がすべてそろっている(string effect)
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        foreach (var v in VoiceSettings.All)
            Assert.True(File.Exists(Path.Combine(root, VoiceSettings.SoundOf(v, effect))), $"{v.Name} の {effect} が無い");
    }

    [Fact]
    public void 役の掛け声はどの声でもすべての役でファイルがある()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        foreach (var v in VoiceSettings.All)
            foreach (var yaku in YakuEffects.All)
            {
                string path = VoiceSettings.YakuSoundOf(v, yaku);
                Assert.True(File.Exists(Path.Combine(root, path)), $"{v.Name} の {yaku.Name} が無い({path})");
            }
    }

    [Fact]
    public void 四国めたんの声は掛け声も役もすべてそろっている()
    {
        var metan = VoiceSettings.Parse("metan");
        Assert.Equal("metan", metan.Id);
        Assert.Equal("VOICEVOX:四国めたん", metan.Credit);
        Assert.Equal("sounds/voices/metan/pon.wav", VoiceSettings.SoundOf(metan, "pon"));
        Assert.Equal("sounds/voices/metan/battle_start.wav", VoiceSettings.SoundOf(metan, "battle_start"));
        Assert.All(YakuEffects.All, y => Assert.StartsWith("sounds/voices/metan/yaku/", VoiceSettings.YakuSoundOf(metan, y)));
    }

    [Fact]
    public void ずんだもんの役の掛け声は役牌をまとめて読みドラや満貫もずんだもんで読む()
    {
        var zundamon = VoiceSettings.Parse("zundamon");
        Assert.Equal("sounds/voices/zundamon/yaku/tanyao.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("断么九")!));
        Assert.Equal("sounds/voices/zundamon/yaku/yakuhai.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("役牌 白")!));
        Assert.Equal("sounds/voices/zundamon/yaku/yakuhai.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("場風牌")!));
        Assert.Equal("sounds/voices/zundamon/yaku/dora.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("ドラ")!));
        Assert.Equal("sounds/voices/zundamon/yaku/uradora.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("裏ドラ")!));
        Assert.Equal("sounds/voices/zundamon/yaku/mangan.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("満貫")!));
        // ずんだもんの声はすべての役・ドラ・区切りにある(標準の声に戻るものが無い。抜きドラも)
        Assert.All(YakuEffects.All, y => Assert.StartsWith("sounds/voices/zundamon/yaku/", VoiceSettings.YakuSoundOf(zundamon, y)));
        Assert.Equal("sounds/voices/zundamon/yaku/nukidora.wav", VoiceSettings.YakuSoundOf(zundamon, YakuEffects.Find("抜きドラ")!));
        Assert.Equal("sounds/yaku/tanyao.wav", VoiceSettings.YakuSoundOf(VoiceSettings.Standard, YakuEffects.Find("断么九")!));
    }

    [Fact]
    public void 役の掛け声は役を見せている間に言い終わる()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "Mahjong.Web", "wwwroot");
        foreach (var v in VoiceSettings.All)
            foreach (var yaku in YakuEffects.All.Where(y => y.Tier != YakuTier.Limit))   // 区切りは点数を数える間に鳴る
            {
                // 役満は役満の時間、ほかは役 1 つの時間(声ごとの下限まで延ばす)。役満かどうかは役の格で見る
                int shownMs = yaku.Tier == YakuTier.Yakuman ? Mahjong.Web.Components.ResultReveal.BigMs
                    : Math.Max(Mahjong.Web.Components.ResultReveal.YakuMs, v.YakuMs);
                string path = Path.Combine(root, VoiceSettings.YakuSoundOf(v, yaku));
                byte[] wav = File.ReadAllBytes(path);
                int bytesPerSecond = BitConverter.ToInt32(wav, 28);
                double ms = (wav.Length - 44) * 1000.0 / bytesPerSecond;
                Assert.True(ms <= shownMs, $"{v.Name} の {yaku.Name} は {ms:0} ms で、見せる時間 {shownMs} ms より長い");
            }
    }
}

/// <summary>GitHub の鍵をこの端末に保存する。</summary>
public class GitHubTokenTests
{
    private sealed class Storage(bool canSave) : IKeyValueStorage
    {
        private readonly Dictionary<string, string> _data = new();
        public Task<string?> GetAsync(string key) => Task.FromResult(_data.GetValueOrDefault(key));
        public Task SetAsync(string key, string value) { if (canSave) _data[key] = value; return Task.CompletedTask; }
        public Task RemoveAsync(string key) { _data.Remove(key); return Task.CompletedTask; }
    }

    private static readonly Microsoft.Extensions.Configuration.IConfiguration Config =
        new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();

    [Fact]
    public async Task 保存できたら次に開いても鍵が残る()
    {
        var storage = new Storage(canSave: true);
        Assert.True(await new GitHubLinkRepository(storage, Config).SetTokenAsync("  github_pat_x  "));
        var reopened = new GitHubLinkRepository(storage, Config);
        await reopened.LoadAsync();
        Assert.Equal("github_pat_x", reopened.Token);
    }

    [Fact]
    public async Task 保存できない端末では分かるようにする()
    {
        var repo = new GitHubLinkRepository(new Storage(canSave: false), Config);
        Assert.False(await repo.SetTokenAsync("github_pat_x"));
        Assert.True(repo.HasToken);   // 開いている間は使える
        Assert.True(await repo.SetTokenAsync(null));
        Assert.False(repo.HasToken);
    }
}
