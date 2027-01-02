namespace Mahjong.Web.Game;

/// <summary>遊び方の種類。URL の ?mode=… で選ぶ。遊べるモードは管理者画面で決めて ?modes=… に入れる(2 つ以上ならモード選択画面が出る)。</summary>
public enum GameMode
{
    /// <summary>通常モード(普通の麻雀)。</summary>
    Normal,

    /// <summary>ヒロインモード(専用の牌で、女の子を選んで好感度を上げる)。</summary>
    Heroine,

    /// <summary>対戦モード(ほかの人と最大 4 人で対局する。足りない席は CPU。通常の牌だけ)。</summary>
    Battle,
}

public static class GameModes
{
    /// <summary>
    /// モード選択画面のいちばん下の「リアルで麻雀大会を主催する」を出すかの URL の設定(meetup=1 で出す)。
    /// 遊べるモードとは別に、管理者画面で付け外しする。押すと、日程調整 Web アプリ「あつまるくん」に移る。
    /// </summary>
    public const string MeetupKey = "meetup";

    /// <summary>「リアルで麻雀大会を主催する」で移る、日程調整 Web アプリ「あつまるくん」の URL。</summary>
    public const string MeetupUrl = "https://atsumaru-curo.onrender.com/";

    /// <summary>URL の meetup= の値から、「リアルで麻雀大会を主催する」を出すかを決める(1 なら出す)。</summary>
    public static bool ParseMeetup(string? value) => value == "1";

    /// <summary>管理者画面に並べる順。</summary>
    public static readonly GameMode[] All = [GameMode.Normal, GameMode.Heroine, GameMode.Battle];

    /// <summary>URL の mode= に書く値。</summary>
    public static string ToQuery(GameMode mode) => mode switch
    {
        GameMode.Heroine => "heroine",
        GameMode.Battle => "battle",
        _ => "normal",
    };

    /// <summary>URL の mode= の値からモードを決める。無い・知らない値なら通常モード。</summary>
    public static GameMode Parse(string? value) => value?.ToLowerInvariant() switch
    {
        "heroine" => GameMode.Heroine,
        "battle" => GameMode.Battle,
        _ => GameMode.Normal,
    };

    public static string DisplayName(GameMode mode) => mode switch
    {
        GameMode.Heroine => "おでかけモード",
        GameMode.Battle => "対戦モード",
        _ => "通常モード",
    };

    public static string Description(GameMode mode) => mode switch
    {
        GameMode.Heroine => "専用の牌で遊ぶ。対局前に一緒におでかけに行く子を選び、和了するたびに好感度(ハート最大5個)が1つ増える。ハートが5個貯まると告白され、特別な画像が手に入り、その子のキャラクタースタンプ(ある子だけ)をどのモードの対局でも使えるようになる。好感度が 1 以上になった子のアイコンも手に入る(管理者でない人は、手に入れたアイコン・キャラクタースタンプだけ使える)。",
        GameMode.Battle => "ほかの人と最大4人で対局する(通常の牌)。部屋を作って番号か招待 URL を送り、そろったら開始。足りない席は CPU が入る。制限時間と CPU の強さは部屋を作った人が待機画面で選ぶ。対戦サーバーにつなぐのはこのモードだけ。",
        _ => "標準のリーチ麻雀。",
    };

    /// <summary>モード選択画面で、遊ぶ人に見せる説明。</summary>
    public static string PlayerDescription(GameMode mode) => mode switch
    {
        GameMode.Heroine => "和了するたびに好感度が上がり、ハートが5個貯まると……? 好感度を上げると、対局で使えるアイコンやスタンプも手に入ります。",
        GameMode.Battle => "ほかの人と最大4人でオンライン対局。部屋を作って友だちを招待しよう。足りない席は CPU が入ります。",
        _ => "CPU 3人と打つ、標準のリーチ麻雀。",
    };

    /// <summary>モード選択画面で、モードの名前の横に付ける短い札(1 人用かオンラインか)。</summary>
    public static string PlayerTag(GameMode mode) => mode == GameMode.Battle ? "オンライン対戦" : "1人用";

    /// <summary>牌画像のフォルダ(wwwroot/images/ からの相対パス)。</summary>
    public static string TileFolder(GameMode mode) => mode switch
    {
        GameMode.Heroine => "heroine/tiles",
        _ => "tiles",
    };

    /// <summary>
    /// そのモードで遊ぶ URL。<paramref name="baseUri"/> はアプリの基準 URL(NavigationManager.BaseUri、末尾は /)。
    /// 通常モードは mode を付けない(今までの URL のままで遊べるようにする)。
    /// CPU の強さは既定値(全員 Lv2)のとき、雀卓は既定値(緑の羅紗)のときは付けない。
    /// </summary>
    /// <remarks>オートの強さ(<paramref name="autoLevel"/>)は既定値(Lv5)のときは付けない。</remarks>
    /// <remarks>シード(<paramref name="seed"/>)は null(ランダム)のときは付けない。</remarks>
    public static string PlayUrl(string baseUri, GameMode mode, IReadOnlyList<Mahjong.AI.AiLevel>? cpuLevels = null, TableStyle? table = null,
        Mahjong.AI.AiLevel? autoLevel = null, int? seed = null) =>
        ShareUrl(baseUri, [mode], cpuLevels, table, autoLevel, seed);

    /// <summary>
    /// 管理者画面で発行する URL。<paramref name="modes"/> は URL を送られた人が遊べるモード。
    /// 1 つだけなら今までと同じ ?mode=…(モード選択画面を出さずにそのモードを開く。通常モードは何も付けない)、
    /// 2 つ以上なら ?modes=normal,heroine,battle(開くとモード選択画面が出る)にする。
    /// </summary>
    public static string ShareUrl(string baseUri, IEnumerable<GameMode> modes, IReadOnlyList<Mahjong.AI.AiLevel>? cpuLevels = null, TableStyle? table = null,
        Mahjong.AI.AiLevel? autoLevel = null, int? seed = null, IEnumerable<string>? confessed = null,
        IReadOnlyDictionary<string, int>? hearts = null, VoiceStyle? voice = null, IReadOnlyDictionary<string, HeroineVoice>? heroineVoices = null,
        VoiceStyle? yakuVoice = null, IReadOnlyDictionary<BgmScene, BgmTrack>? bgms = null, IReadOnlyDictionary<string, BgmTrack>? loveBgms = null,
        IEnumerable<string>? heroines = null, IEnumerable<string>? stamps = null, bool textStamps = true, IEnumerable<string>? icons = null,
        bool meetup = false)
    {
        var set = modes.ToHashSet();
        var list = All.Where(set.Contains).ToList();
        if (list.Count == 0) list.Add(GameMode.Normal);
        var query = new List<string>();
        if (list.Count > 1) query.Add($"modes={string.Join(",", list.Select(ToQuery))}");
        else if (list[0] != GameMode.Normal) query.Add($"mode={ToQuery(list[0])}");
        // CPU の強さは通常・ヒロインモードの分(対戦モードは部屋主が待機画面で席ごとに選ぶ)
        bool hasCpu = list.Any(m => m != GameMode.Battle);
        if (hasCpu && cpuLevels is not null && !CpuSettings.IsDefault(cpuLevels)) query.Add($"cpu={CpuSettings.ToQuery(cpuLevels)}");
        if (table is not null && !TableSettings.IsDefault(table)) query.Add($"table={table.Id}");
        if (voice is not null && !VoiceSettings.IsDefault(voice)) query.Add($"voice={voice.Id}");
        // 役の読み上げの声(掛け声と同じなら付けない。付いていなければ掛け声と同じ声になる)
        if (yakuVoice is not null && yakuVoice.Id != (voice ?? VoiceSettings.Default).Id) query.Add($"yvoice={yakuVoice.Id}");
        // 場面ごとの BGM(既定の曲なら付けない)。モード選択画面はモードが 2 つ以上、ヒロインのメイン画面はヒロインモードがあるときだけ
        foreach (var scene in BgmSceneUi.ScenesFor(list))
        {
            if (bgms is not null && bgms.TryGetValue(scene.Scene, out var track) && BgmSettings.ToQueryValue(scene.Scene, track) is { } value)
                query.Add($"{scene.Key}={value}");
        }
        if (autoLevel is { } lv && lv != DefaultAutoLevel) query.Add($"autolv={(int)lv}");
        if (seed is { } s) query.Add($"seed={s}");
        // 解放する(遊べる)女の子(ヒロインモードがあるときだけ。全員なら付けない)
        if (list.Contains(GameMode.Heroine) && ToHeroinesQuery(heroines) is { Length: > 0 } hs) query.Add($"heroines={hs}");
        // 告白済みにする女の子(ヒロインモードがあるときだけ)
        if (list.Contains(GameMode.Heroine) && ToConfessedQuery(confessed) is { Length: > 0 } c) query.Add($"confessed={c}");
        // 好感度(ハートの数)を決める女の子(ヒロインモードがあるときだけ)
        if (list.Contains(GameMode.Heroine) && ToHeartsQuery(hearts) is { Length: > 0 } hq) query.Add($"hearts={hq}");
        // 女の子の声(ヒロインモードがあるときだけ。標準の子は付けない)
        if (list.Contains(GameMode.Heroine) && HeroineVoices.ToQuery(heroineVoices) is { Length: > 0 } hv) query.Add($"hvoice={hv}");
        // 告白の場面の BGM(ヒロインモードがあるときだけ。既定の曲の子は付けない)
        if (list.Contains(GameMode.Heroine) && LoveBgm.ToQuery(loveBgms) is { Length: > 0 } lb) query.Add($"{LoveBgm.Key}={lb}");
        // 使えるキャラクタースタンプ(1 つも無ければ付けない。付いていなければキャラクタースタンプは出ない)
        if (Stamps.ToQuery(stamps) is { Length: > 0 } st) query.Add($"{Stamps.Key}={st}");
        // 吹き出しのスタンプ(文字のスタンプ)を使わせないときだけ付ける
        if (!textStamps) query.Add($"{Stamps.TextKey}=0");
        // 選べるアイコン(1 つも無ければ付けない。付いていなければアイコンは選べない)
        if (OwnerIcons.ToQuery(icons) is { Length: > 0 } ic) query.Add($"{OwnerIcons.Key}={ic}");
        // モード選択画面に「リアルで麻雀大会を主催する」を出すときだけ付ける
        if (meetup) query.Add($"{MeetupKey}=1");
        return query.Count == 0 ? baseUri : $"{baseUri}?{string.Join("&", query)}";
    }

    /// <summary>
    /// URL から、遊べるモードを決める。?modes=… があればその中の知っているモード(並びは <see cref="All"/> の順)、
    /// 無い(または知らない値だけ)なら ?mode=… のモード 1 つ、どちらも無ければ通常モードだけ。
    /// </summary>
    public static IReadOnlyList<GameMode> ParseAllowed(string? modes, string? mode)
    {
        var listed = (modes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => TryParse(v, out var m) ? m : (GameMode?)null)
            .OfType<GameMode>()
            .ToHashSet();
        if (listed.Count > 0) return All.Where(listed.Contains).ToArray();
        return [Parse(mode)];
    }

    /// <summary>
    /// 開いたときのモード。?mode=… が遊べるモードの中にあればそのモード、遊べるモードが 1 つならそれ、
    /// それ以外は null(モード選択画面を出す)。
    /// </summary>
    public static GameMode? InitialMode(IReadOnlyList<GameMode> allowed, string? mode)
    {
        if (TryParse(mode, out var m) && allowed.Contains(m)) return m;
        return allowed.Count == 1 ? allowed[0] : null;
    }

    /// <summary>URL に書く値(normal・heroine・battle)からモードを決める。知らない値なら false。</summary>
    public static bool TryParse(string? value, out GameMode mode)
    {
        mode = Parse(value);
        return mode != GameMode.Normal || string.Equals(value, "normal", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>今の URL を、遊ぶモードだけ変えた URL にする(ほかの値はそのまま)。null ならモードを外す。</summary>
    public static string WithMode(string uri, GameMode? mode)
    {
        var u = new Uri(uri);
        var parts = u.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.StartsWith("mode=", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (mode is { } m) parts.Add($"mode={ToQuery(m)}");
        return u.GetLeftPart(UriPartial.Path) + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");
    }


    /// <summary>
    /// 解放する女の子を URL の heroines= の値にする(知っている子だけ、紹介の順)。全員・だれもいないときは空(付けない。全員遊べる)。
    /// </summary>
    public static string ToHeroinesQuery(IEnumerable<string>? heroineIds)
    {
        var set = (heroineIds ?? []).ToHashSet();
        var list = HeroineCatalog.All.Where(h => set.Contains(h.Id)).ToList();
        return list.Count == 0 || list.Count == HeroineCatalog.All.Count ? "" : string.Join(",", list.Select(h => h.Id));
    }

    /// <summary>
    /// URL の heroines= の値から、遊べる女の子を読む(紹介の順)。無い・知らない ID だけなら全員
    /// (解放を選べるようにする前に発行した URL も、今までどおり全員遊べる)。
    /// </summary>
    public static IReadOnlyList<Heroine> ParseHeroines(string? value)
    {
        var set = (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
        var list = HeroineCatalog.All.Where(h => set.Contains(h.Id)).ToArray();
        return list.Length > 0 ? list : HeroineCatalog.All;
    }

    /// <summary>告白済みにする女の子を URL の confessed= の値にする(知っている子だけ、紹介の順に並べる)。</summary>
    public static string ToConfessedQuery(IEnumerable<string>? heroineIds)
    {
        var set = (heroineIds ?? []).ToHashSet();
        return string.Join(",", HeroineCatalog.All.Where(h => set.Contains(h.Id)).Select(h => h.Id));
    }

    /// <summary>URL の confessed= の値から、告白済みにする女の子を読む(知らない ID は無視)。</summary>
    public static IReadOnlyList<string> ParseConfessed(string? value)
    {
        var set = (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
        return HeroineCatalog.All.Where(h => set.Contains(h.Id)).Select(h => h.Id).ToArray();
    }


    /// <summary>好感度を決める女の子を URL の hearts= の値にする(例: rena:3,miu:5。知っている子だけ、紹介の順。0〜5 に収める)。</summary>
    public static string ToHeartsQuery(IReadOnlyDictionary<string, int>? hearts) =>
        hearts is null ? "" : string.Join(",", HeroineCatalog.All
            .Where(h => hearts.ContainsKey(h.Id))
            .Select(h => $"{h.Id}:{Math.Clamp(hearts[h.Id], 0, Heroine.MaxHearts)}"));

    /// <summary>URL の hearts= の値から、女の子ごとの好感度を読む(知らない ID・数でないものは無視)。</summary>
    public static IReadOnlyDictionary<string, int> ParseHearts(string? value)
    {
        var result = new Dictionary<string, int>();
        foreach (var part in (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kv = part.Split(':');
            if (kv.Length == 2 && HeroineCatalog.Find(kv[0].Trim()) is { } h && int.TryParse(kv[1], out int n))
                result[h.Id] = Math.Clamp(n, 0, Heroine.MaxHearts);
        }
        return result;
    }

    /// <summary>オート(AI が代わりに打つ)の強さの既定値(Lv3 押し引き。前は Lv5)。</summary>
    public const Mahjong.AI.AiLevel DefaultAutoLevel = Mahjong.AI.AiLevel.Defensive;

    /// <summary>URL の autolv= の値からオートの強さを決める。1〜5 でなければ既定値(Lv3)。</summary>
    public static Mahjong.AI.AiLevel ParseAutoLevel(string? value) =>
        int.TryParse(value, out int lv) && CpuSettings.Levels.Contains((Mahjong.AI.AiLevel)lv) ? (Mahjong.AI.AiLevel)lv : DefaultAutoLevel;
}
