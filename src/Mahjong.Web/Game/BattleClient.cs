using Mahjong.Core;
using Mahjong.Engine;
using Mahjong.Online;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;

namespace Mahjong.Web.Game;

/// <summary>サーバーとのつながり具合。</summary>
public enum BattleConnection { None, Connecting, Connected, Reconnecting, Failed }

/// <summary>
/// 対戦モードのブラウザ側。サーバー(Mahjong.Server)に SignalR でつなぎ、部屋の様子と対局の画面を受け取る。
/// 対局はサーバーで進み、ここは受け取った画面を見せて、操作をサーバーへ送るだけ。
/// サーバーは自分が席 0 になるよう席を回して送ってくるので、対局画面はひとり用と同じものを使える。
/// 対戦モードを開いたときだけ使い、通常モード・ヒロインモードではサーバーにつながない。
/// </summary>
public sealed class BattleClient(IKeyValueStorage storage) : IGameSession, IAsyncDisposable
{
    private const string PlayerIdKey = "mahjong.battle.playerId";
    private const string NameKey = "mahjong.battle.name";
    private const string RoomKey = "mahjong.battle.room";
    private const string AiSupportKey = "mahjong.battle.aiSupport";

    /// <summary>管理者の合言葉を保存しておく名前(管理者画面で入れる。この端末にだけ置く)。</summary>
    public const string OwnerKeyName = "mahjong.battle.ownerKey";

    /// <summary>管理者が決めた自分の席の見た目と声を保存しておく名前。</summary>
    public const string OwnerStyleName = "mahjong.battle.ownerStyle";

    /// <summary>自分の席の近くに出すアイコン(誰でも選べる。詳細設定で選ぶ)を保存するキー。</summary>
    public const string IconKey = "mahjong.icon";

    private HubConnection? _hub;
    private BattleSnapshot? _snapshot;
    private bool _showGame;        // 対局画面を出すか(終局のあと「待機画面へ」で false)
    private bool _sentTurn;        // 送った手番の操作の返事(次の画面)を待っているか
    private bool _sentCall;
    private bool _sentReady;

    public event Action? Changed;

    public BattleConnection Connection { get; private set; }

    /// <summary>つながらなかった・部屋に入れなかった理由。</summary>
    public string? Message { get; private set; }

    /// <summary>入っている部屋(入っていなければ null)。</summary>
    public RoomState? Room { get; private set; }

    /// <summary>この端末の ID(ブラウザに保存し、つなぎ直しても同じ席に戻れるようにする)。</summary>
    public string PlayerId { get; private set; } = "";

    /// <summary>自分の名前(ブラウザに保存する)。</summary>
    public string Name { get; set; } = "";

    /// <summary>AI サポートを使うか(この端末の希望。部屋に入ったときにサーバーへ送る)。</summary>
    public bool AiSupport { get; private set; }

    /// <summary>サーバーの URL。</summary>
    public string ServerUrl { get; private set; } = "";

    /// <summary>テスト用: 接続の設定を変える(テスト用サーバーにつなぐなど)。</summary>
    public Action<Microsoft.AspNetCore.Http.Connections.Client.HttpConnectionOptions>? ConfigureHttp { get; set; }

    /// <summary>つながらなかったときに、もう一度試すまでの時間。</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(15);

    // ───── つなぐ・部屋 ─────

    /// <summary>保存しておいた ID と名前を読み込む。</summary>
    public async Task LoadAsync()
    {
        PlayerId = await storage.GetAsync(PlayerIdKey) ?? "";
        if (PlayerId.Length == 0)
        {
            PlayerId = Guid.NewGuid().ToString("N");
            await storage.SetAsync(PlayerIdKey, PlayerId);
        }
        Name = await storage.GetAsync(NameKey) ?? "";
        AiSupport = await storage.GetAsync(AiSupportKey) == "1";
        OwnerStyle = OwnerStyle.Parse(await storage.GetAsync(OwnerStyleName));
        PlayerIcon = OwnerIcons.Find(await storage.GetAsync(IconKey))?.Id;
    }

    /// <summary>前に入っていた部屋の番号(読み込み直したときに戻るため)。</summary>
    public Task<string?> LastRoomAsync() => storage.GetAsync(RoomKey);

    /// <summary>
    /// サーバーにつなぐ。Render の無料プランは使われていないと眠っているので、起きるまで 1 分ほどかかることがある。
    /// </summary>
    public async Task<bool> ConnectAsync(string serverUrl)
    {
        if (_hub is not null && Connection == BattleConnection.Connected) return true;
        ServerUrl = serverUrl.TrimEnd('/');
        Message = null;
        Connection = BattleConnection.Connecting;
        Notify();

        if (_hub is not null) await _hub.DisposeAsync();
        _hub = new HubConnectionBuilder()
            .WithUrl(ServerUrl + BattleHubNames.Path, o => ConfigureHttp?.Invoke(o))
            .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(30)])
            .Build();
        _hub.ServerTimeout = TimeSpan.FromSeconds(60);
        _hub.On<RoomState>(BattleHubNames.RoomUpdated, OnRoom);
        _hub.On<BattleSnapshot>(BattleHubNames.SnapshotUpdated, OnSnapshot);
        _hub.Reconnecting += _ => { Connection = BattleConnection.Reconnecting; Notify(); return Task.CompletedTask; };
        _hub.Reconnected += async _ =>
        {
            Connection = BattleConnection.Connected;
            // 新しい接続で、同じ部屋・同じ席に戻る
            if (Room is not null) await JoinAsync(Room.Code);
            Notify();
        };
        _hub.Closed += _ =>
        {
            Connection = BattleConnection.Failed;
            Message = "サーバーとの接続が切れました。";
            Notify();
            return Task.CompletedTask;
        };

        // 眠っているサーバーが起きるまで、何度か試す(合わせて 2 分ほど)
        for (int attempt = 0; attempt < 8; attempt++)
        {
            try
            {
                await _hub.StartAsync();
                Connection = BattleConnection.Connected;
                Notify();
                return true;
            }
            catch (Exception) when (attempt < 7)
            {
                await Task.Delay(RetryDelay);
            }
            catch (Exception ex)
            {
                Connection = BattleConnection.Failed;
                Message = $"サーバーにつながりませんでした({ex.Message})";
                Notify();
            }
        }
        return false;
    }

    /// <summary>
    /// 切れた接続をつなぎ直し、入っていた部屋(対局中なら同じ席)に戻る。自動のつなぎ直しをあきらめたあと
    /// (スマホを長く閉じていた など)に「もう一度つなぐ」で呼ぶ。サーバーは切れた人を部屋から出したり CPU に任せたりしているので、入り直す。
    /// </summary>
    public async Task<bool> ReconnectAsync(string serverUrl)
    {
        if (!await ConnectAsync(serverUrl)) return false;
        return Room is not { } room || await JoinAsync(room.Code);
    }

    public async Task SaveNameAsync()
    {
        Name = RoomName(Name);
        await storage.SetAsync(NameKey, Name);
    }

    public async Task<bool> CreateRoomAsync()
    {
        if (_hub is null) return false;
        await SaveNameAsync();
        _lastVersion = 0;   // 新しい部屋の画面の番号は 1 から
        WantedRoom = AnyRoom;   // 番号はまだ分からないので、届いた部屋の様子を使う
        return await HandleJoinAsync(await TryJoinAsync(() => _hub.InvokeAsync<JoinResult>(BattleHubNames.CreateRoom, PlayerId, Name)));
    }

    public async Task<bool> JoinAsync(string code)
    {
        if (_hub is null) return false;
        await SaveNameAsync();
        if (Room?.Code != code.Trim()) _lastVersion = 0;   // ほかの部屋に入るときは、画面の番号は 1 から(同じ部屋に入り直すときは続きの番号)
        WantedRoom = code.Trim();
        return await HandleJoinAsync(await TryJoinAsync(() => _hub.InvokeAsync<JoinResult>(BattleHubNames.JoinRoom, code.Trim(), PlayerId, Name)));
    }

    /// <summary>部屋を作る・入る。送れなかったら(接続が切れかけているときなど)、入れなかった理由として返す。</summary>
    private static async Task<JoinResult> TryJoinAsync(Func<Task<JoinResult>> invoke)
    {
        try { return await invoke(); }
        catch (Exception) { return new JoinResult(null, "サーバーと通信できませんでした。少し待ってから、もう一度試してください。"); }
    }

    /// <summary>返事を待たない操作を送る。送れなかったら何もしない(画面で例外のエラーを出さない。つなぎ直すと最新の様子が届く)。</summary>
    private async Task TrySendAsync(Func<HubConnection, Task> invoke)
    {
        if (_hub is null) return;
        try { await invoke(_hub); }
        catch (Exception) { }
    }

    private async Task<bool> HandleJoinAsync(JoinResult result)
    {
        if (result.Room is null)
        {
            Message = result.Error;
            Room = null;
            WantedRoom = null;
            await storage.RemoveAsync(RoomKey);
            Notify();
            return false;
        }
        Message = null;
        WantedRoom = result.Room.Code;
        OnRoom(result.Room);
        await storage.SetAsync(RoomKey, result.Room.Code);
        if (result.Room.Seats.FirstOrDefault(s => s.Seat == result.Room.YourSeat)?.AiSupport != AiSupport) await SetAiSupportAsync(AiSupport);
        _sentIcon = Unsent;   // 部屋に入ったら(つなぎ直したときも)アイコンを送り直す
        await VerifyOwnerAsync();
        return true;
    }

    public async Task LeaveRoomAsync()
    {
        ClearGame();
        Room = null;
        WantedRoom = null;
        await storage.RemoveAsync(RoomKey);
        Notify();
        if (Connection == BattleConnection.Connected) await TrySendAsync(h => h.InvokeAsync(BattleHubNames.LeaveRoom));
    }

    public async Task UpdateSettingsAsync(BattleSettings settings)
    {
        await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.UpdateSettings, settings));
    }

    /// <summary>待機画面で手で入れたスコアシートを部屋に預ける(部屋主だけ)。返り値は預けられたか。</summary>
    public async Task<bool> SetManualScoreBookAsync(ManualScoreBook book)
    {
        if (_hub is null || Room is null) return false;
        try { return await _hub.InvokeAsync<bool>(BattleHubNames.SetManualScoreBook, book); }
        catch (Exception) { return false; }
    }

    /// <summary>スコアシートの「部屋番号：」に書く番号(部屋主が手で入れたもの。無ければ部屋の番号)。</summary>
    public string? ScoreBookLabel => _snapshot?.ScoreBookLabel ?? Room?.ScoreBookLabel ?? Room?.Code;

    /// <summary>AI サポートを使うかを決める(この端末に保存し、サーバーにも伝えてほかの人に見えるようにする)。</summary>
    public async Task SetAiSupportAsync(bool on)
    {
        AiSupport = on;
        await storage.SetAsync(AiSupportKey, on ? "1" : "0");
        Notify();
        if (Room is not null) await TrySendAsync(h => h.InvokeAsync(BattleHubNames.SetAiSupport, on));
    }

    /// <summary>サーバーが合言葉を確かめた管理者か(対局画面の「詳細設定」に、管理者だけの設定を出す)。</summary>
    public bool IsOwner { get; private set; }

    /// <summary>管理者が決めた自分の席の見た目と声。</summary>
    public OwnerStyle OwnerStyle { get; private set; } = OwnerStyle.None;

    /// <summary>
    /// この端末に合言葉があれば、サーバーに確かめてもらう(部屋に入るたび。つなぎ直したときも)。
    /// 合っていれば管理者になり、「みんなにも」を選んでいれば、自分の席の見た目と声も部屋の全員に送ってもらう。
    /// </summary>
    public async Task VerifyOwnerAsync()
    {
        string? key = await OwnerKeyAsync();
        bool owner = false;
        if (!string.IsNullOrWhiteSpace(key) && _hub is not null)
        {
            try { owner = await _hub.InvokeAsync<bool>(BattleHubNames.SetSeatStyle, key, OwnerStyle.Shared); }
            catch (Exception) { owner = IsOwner; }   // 送れなかったら今のまま(つなぎ直したときにもう一度確かめる)
        }
        if (owner == IsOwner) return;
        IsOwner = owner;
        Notify();
    }

    /// <summary>この端末に管理者の合言葉が入っているか。</summary>
    public async Task<bool> HasOwnerKeyAsync() => !string.IsNullOrWhiteSpace(await storage.GetAsync(OwnerKeyName));

    /// <summary>
    /// 管理者の合言葉をこの端末に保存する(null・空なら消す)。つながっていれば、すぐサーバーに確かめてもらい、違っていたら保存しない。
    /// 対戦サーバーにつながっていなくても(通常・ヒロインモードの開始画面など)、<paramref name="serverUrl"/> があれば確かめるだけの URL に送って確かめる
    /// (このときは部屋の管理者にはならない。部屋に入ったときに改めて確かめる)。
    /// 返り値は true: 合っていた、false: 違っていた(保存しない)、null: 確かめられなかった(保存だけして、部屋に入ったときに確かめる)。
    /// </summary>
    public async Task<bool?> SaveOwnerKeyAsync(string? key, string serverUrl = "")
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            await storage.RemoveAsync(OwnerKeyName);
            IsOwner = false;
            _savedKeyVerified = false;
            Notify();
            return false;
        }
        key = key.Trim();
        bool? matched = null;
        if (Connection == BattleConnection.Connected && _hub is not null)
        {
            try { matched = await _hub.InvokeAsync<bool>(BattleHubNames.SetSeatStyle, key, OwnerStyle.Shared); }
            catch (Exception) { matched = null; }   // 送れなかったら確かめられなかったことにする
        }
        bool byHub = matched is not null;
        if (matched is null && serverUrl.Length > 0) matched = await VerifyOwnerKeyAsync(key, serverUrl);
        if (matched == false)
        {
            // 違う合言葉は残さない(前に入れていた合言葉もそのまま。管理者かどうかも今のまま)
            return false;
        }
        await storage.SetAsync(OwnerKeyName, key);
        if (matched == true && byHub && !IsOwner) IsOwner = true;
        if (matched == true) _savedKeyVerified = true;   // 通常・ヒロインモードでも管理者になる
        Notify();
        return matched;
    }

    /// <summary>管理者が自分の席の見た目と声を変えた(この端末に保存し、「みんなにも」ならサーバーにも送る。「自分だけ」に戻したら取り消す)。</summary>
    public async Task SetOwnerStyleAsync(OwnerStyle style)
    {
        OwnerStyle = style;
        await storage.SetAsync(OwnerStyleName, style.Format());
        Notify();
        if (IsOwner && Room is not null && await OwnerKeyAsync() is { } key)
            await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.SetSeatStyle, key, style.Shared));
    }

    /// <summary>
    /// 部屋の CPU の強さを変える(管理者だけ。<paramref name="levels"/> は席 0〜3 の順。対局中でも変えられ、待機画面の設定にも入る)。
    /// </summary>
    public async Task SetCpuLevelsAsync(IReadOnlyList<Mahjong.AI.AiLevel> levels)
    {
        if (IsOwner && Room is not null && await OwnerKeyAsync() is { } key)
            await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.SetCpuLevels, key, levels.Select(l => (int)l).ToArray()));
    }

    // ───── 対局中に一回だけ入れる合言葉(保存しない) ─────

    private string? _sessionKey;   // 対局中に入れた合言葉(この対局が終わるまでメモリーにだけ置く)

    private bool _localSessionOwner;   // 対局中に入れた合言葉が合っていた(終局まで)
    private bool _savedKeyVerified;    // この端末に保存した合言葉(クレジットで入れたもの)が合っていると確かめた

    /// <summary>
    /// 通常モード・ヒロインモードで管理者か(対戦モードは <see cref="IsOwner"/>)。対局中に入れた合言葉が合っていたとき(終局まで)と、
    /// クレジットで入れて保存した合言葉が合っていると確かめたとき(消すまで。どのモードでも管理者になる)。
    /// </summary>
    public bool IsLocalOwner => _localSessionOwner || _savedKeyVerified;

    /// <summary>
    /// 保存した合言葉を確かめて、合っていれば通常モード・ヒロインモードでも管理者にする(モードの画面を開いたとき。保存していなければ何もしない)。
    /// 一度確かめたら、開いている間はもう確かめない。
    /// </summary>
    public async Task CheckSavedOwnerAsync(string serverUrl)
    {
        if (_savedKeyVerified || !await HasOwnerKeyAsync()) return;
        if (await VerifySavedOwnerKeyAsync(serverUrl) != true) return;
        _savedKeyVerified = true;
        Notify();
    }

    /// <summary>対局中に入れた合言葉を持っているか。</summary>
    public bool HasSessionKey => _sessionKey is not null;

    /// <summary>サーバーに送る合言葉(対局中に入れたもの → この端末に保存したもの の順)。</summary>
    private async Task<string?> OwnerKeyAsync() =>
        _sessionKey ?? (await storage.GetAsync(OwnerKeyName) is { } saved && !string.IsNullOrWhiteSpace(saved) ? saved : null);

    /// <summary>合言葉を確かめる URL に送るときの待ち時間(眠っているサーバーが起きるまで 1 分ほどかかることがある)。</summary>
    public TimeSpan VerifyTimeout { get; set; } = TimeSpan.FromSeconds(90);

    /// <summary>テスト用: 合言葉を確かめる URL に送る HttpClient を作る。</summary>
    public Func<HttpClient>? CreateHttp { get; set; }

    /// <summary>
    /// 対局中に入れた合言葉を確かめる(ドラの枠のいちばん右の牌を 7 回タップして入れる)。端末には保存せず、この対局が終わるまで(<see cref="EndOwnerSessionAsync"/>)だけ使う。
    /// 対戦モード(<paramref name="battle"/>)はハブで確かめ、合っていれば部屋でも管理者になる。通常モード・ヒロインモードは対戦サーバーの確かめるだけの URL に送る。
    /// 返り値は true: 合っていた、false: 違っていた、null: 確かめられなかった(サーバーにつながらない)。
    /// </summary>
    public async Task<bool?> TryOwnerKeyOnceAsync(string? key, bool battle, string serverUrl)
    {
        key = key?.Trim();
        if (string.IsNullOrEmpty(key)) return false;
        bool? matched = null;
        if (battle)
        {
            if (Connection == BattleConnection.Connected && _hub is not null)
            {
                try { matched = await _hub.InvokeAsync<bool>(BattleHubNames.SetSeatStyle, key, OwnerStyle.Shared); }
                catch (Exception) { matched = null; }
            }
        }
        else if (serverUrl.Length > 0)
        {
            matched = await VerifyOwnerKeyAsync(key, serverUrl);
        }
        if (matched != true) return matched;
        _sessionKey = key;
        if (battle) IsOwner = true;
        else _localSessionOwner = true;
        Notify();
        return true;
    }

    /// <summary>
    /// 合言葉を、対戦サーバーの確かめるだけの URL(<c>POST /owner/verify</c>)に送って確かめる(何も保存せず、管理者にもならない)。
    /// 返り値は true: 合っていた、false: 違っていた、null: 確かめられなかった。
    /// </summary>
    public async Task<bool?> VerifyOwnerKeyAsync(string key, string serverUrl)
    {
        if (serverUrl.Length == 0) return null;
        try
        {
            using var http = CreateHttp?.Invoke() ?? new HttpClient();
            http.Timeout = VerifyTimeout;
            using var response = await http.PostAsJsonAsync(serverUrl.TrimEnd('/') + BattleHubNames.OwnerVerifyPath, new OwnerVerifyRequest(key.Trim()));
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<bool>() : null;
        }
        catch (Exception) { return null; }
    }

    /// <summary>この端末に保存した合言葉を、確かめるだけの URL で確かめる(保存していなければ false)。</summary>
    public async Task<bool?> VerifySavedOwnerKeyAsync(string serverUrl)
    {
        bool? matched = await storage.GetAsync(OwnerKeyName) is { } saved && !string.IsNullOrWhiteSpace(saved) ? await VerifyOwnerKeyAsync(saved, serverUrl) : false;
        if (matched == true && !_savedKeyVerified) { _savedKeyVerified = true; Notify(); }
        else if (matched == false && _savedKeyVerified) { _savedKeyVerified = false; Notify(); }
        return matched;
    }

    /// <summary>
    /// 対局中に入れた合言葉を忘れる(終局したとき・対局をやめたとき)。対戦モードで、保存した合言葉が無ければ管理者でもなくなり、
    /// 「みんなにも」で見せていたものも取り消す。
    /// </summary>
    public async Task EndOwnerSessionAsync()
    {
        if (_sessionKey is not { } key) return;
        _sessionKey = null;
        _localSessionOwner = false;
        if (IsOwner && !await HasOwnerKeyAsync())
        {
            IsOwner = false;
            if (Room is not null) await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.SetSeatStyle, key, null));
        }
        Notify();
    }

    /// <summary>席 0〜3 の見た目と声(席 0 が自分。管理者が「みんなにも」を選んだ席だけ)。</summary>
    public IReadOnlyList<SeatStyle?> SeatStyles => _snapshot?.SeatStyles ?? [];

    /// <summary>席 0〜3 の人が選んだアイコン(席 0 が自分)。</summary>
    public IReadOnlyList<string?> SeatIcons => _snapshot?.SeatIcons ?? [];

    /// <summary>自分が選んだアイコンの ID(選んでいなければ null。選べなくなったアイコンでも覚えておき、出すかは画面が決める)。</summary>
    public string? PlayerIcon { get; private set; }

    /// <summary>自分の席の近くに出すアイコンを選ぶ(null で外す。この端末に保存する)。</summary>
    public async Task SetPlayerIconAsync(string? iconId)
    {
        PlayerIcon = OwnerIcons.Find(iconId)?.Id;
        if (PlayerIcon is null) await storage.RemoveAsync(IconKey);
        else await storage.SetAsync(IconKey, PlayerIcon);
        Notify();
    }

    private const string Unsent = "\u0000";
    private string? _sentIcon = Unsent;   // サーバーに送ったアイコン(まだ送っていなければ Unsent)

    /// <summary>
    /// 部屋にいるとき、いま出すアイコン(選んだアイコンのうち、URL の設定と管理者の設定で選べるもの。無ければ null)をサーバーに送る(前に送ったものと同じなら送らない)。
    /// </summary>
    public async Task SyncIconAsync(string? iconId)
    {
        if (Room is null || _hub is null || Connection != BattleConnection.Connected || iconId == _sentIcon) return;
        _sentIcon = iconId;
        try { await _hub.InvokeAsync(BattleHubNames.SetIcon, iconId); }
        catch (Exception) { _sentIcon = Unsent; }   // 送れなかったら、次に描き直したときにもう一度送る
    }

    /// <summary>席 0〜3 に出ているスタンプ(席 0 が自分)。</summary>
    public IReadOnlyList<SeatStamp?> SeatStamps => _snapshot?.SeatStamps ?? [];

    /// <summary>対局中にスタンプを出す(全員の画面に出る)。返り値は出せたか(つながっていない・続けて出しすぎたときは false)。</summary>
    public async Task<bool> SendStampAsync(string stampId)
    {
        if (_hub is null) return false;
        try { return await _hub.InvokeAsync<bool>(BattleHubNames.SendStamp, stampId); }
        catch (Exception) { return false; }
    }

    /// <summary>対局を始める(部屋主だけ。終局のあとの「続けて対局する」は誰でも)。<paramref name="seed"/> は管理者が URL で決めたシード(null ならランダム)。</summary>
    public async Task<bool> StartGameAsync(int? seed = null) => _hub is not null && await _hub.InvokeAsync<bool>(BattleHubNames.StartGame, seed);

    /// <summary>終局の結果を閉じて待機画面に戻る。</summary>
    public void BackToLobby()
    {
        ClearGame();
        Notify();
    }

    private long _lastVersion;   // 最後に使った画面の番号(部屋ごとに 1 から増える)

    private void ClearGame()
    {
        _snapshot = null;   // 画面の番号(_lastVersion)は同じ部屋の中では増え続けるので戻さない(ほかの部屋に入るときに戻す)
        _showGame = false;
        NextGameStarting = false;
        _sentTurn = _sentCall = _sentReady = false;
    }

    internal const string AnyRoom = "*";
    /// <summary>入っている(入ろうとしている)部屋の番号。部屋を作っている間は AnyRoom、部屋にいなければ null。</summary>
    internal string? WantedRoom { get; set; }

    internal void OnRoom(RoomState room)
    {
        // 部屋を出たあと・ほかの部屋に移ったあとに遅れて届いた、前の部屋の様子は使わない
        // (入るときは、入った返事より先に部屋の様子が届くことがあるので、入ろうとしている部屋なら使う)
        if (WantedRoom is null || (WantedRoom != AnyRoom && room.Code != WantedRoom)) return;
        // 同じ部屋の、後から作られた様子より遅れて届いた古い様子も使わない(番号 0 は番号を付けない古いサーバー)
        if (room.Version != 0 && Room is { } now && now.Code == room.Code && room.Version <= now.Version) return;
        Room = room;
        Notify();
    }

    internal void OnSnapshot(BattleSnapshot snapshot)
    {
        if (Room is null) return;   // 部屋を出たあとに届いたもの
        // 後から作られた画面より遅れて届いた古い画面は捨てる(番号 0 は番号を付けない古いサーバーなので、そのまま使う)
        if (snapshot.Version != 0 && snapshot.Version <= _lastVersion) return;
        if (snapshot.Version != 0) _lastVersion = snapshot.Version;
        // 終局の結果を見ているときに次の対局が始まっても、サーバーは最初の配牌まで盤面の無い画面を送ってくる。
        // それを使うと対局画面が無くなり、待機画面が一瞬出てしまうので、盤面が届くまでは終局の画面のまま「始めています」と出す
        if (snapshot.IsRunning && snapshot.View is null && _snapshot is { View: not null, FinalResult: not null })
        {
            NextGameStarting = true;
            Notify();
            return;
        }
        NextGameStarting = false;
        // 対局が始まったら数える(画面の局の切り替わりの演出を、対局ごとに作り直すため)
        if (snapshot.IsRunning && _snapshot?.IsRunning != true) GameCount++;
        // 新しい対局が始まったら(終局の結果を見ていても)対局画面に切り替える
        if (snapshot.IsRunning) _showGame = true;
        else if (_snapshot is null && snapshot.FinalResult is null) return;
        bool joined = _snapshot is null;   // 部屋に入って(入り直して・読み込み直して)最初に届いた対局の画面か
        snapshot = KeepSameResults(snapshot, _snapshot);
        _snapshot = snapshot;
        SaveScoreSheet(snapshot);
        _sentTurn = _sentCall = false;
        if (snapshot.RoundResult is null) _sentReady = false;
        Deadline = snapshot.RemainingMs is int ms ? DateTime.UtcNow.AddMilliseconds(ms) : null;
        // 入り直した・読み込み直したときの最初の画面に入っている前の演出(少し前のポンなど)は出さない(バトルスタートは出す)
        if (snapshot.Effect is { } e && e.Id != Effect?.Id)
            Effect = new EffectInfo(e.Id, e.Name, e.Seat, e.IsBig) { ShownAt = joined && e.Name != "battle_start" ? DateTime.MinValue : DateTime.UtcNow };
        Notify();
    }

    /// <summary>
    /// 届いた画面の局の結果・終局の結果が、手元の画面のものと中身が同じなら、手元のもの(同じインスタンス)を使う。
    /// サーバーは局の結果を見せている間も、ほかの人が「次へ」を押した・スタンプを出したなどで画面を送り直し、そのたびに新しいインスタンスが届く。
    /// 画面は結果のインスタンスで点数計算の演出(ResultReveal)を作り直すので、そのままだと同じ結果の演出が何度も出てしまう。
    /// </summary>
    internal static BattleSnapshot KeepSameResults(BattleSnapshot next, BattleSnapshot? now)
    {
        if (now is null) return next;
        if (next.RoundResult is { } r && now.RoundResult is { } r0 && !ReferenceEquals(r, r0) && SameJson(r, r0))
            next = next with { RoundResult = r0 };
        if (next.FinalResult is { } g && now.FinalResult is { } g0 && !ReferenceEquals(g, g0) && SameJson(g, g0))
            next = next with { FinalResult = g0 };
        return next;
    }

    private static bool SameJson<T>(T a, T b) =>
        System.Text.Json.JsonSerializer.Serialize(a) == System.Text.Json.JsonSerializer.Serialize(b);

    // ───── 対局画面(IGameSession) ─────

    /// <summary>終局の結果を見ているときに次の対局が始まり、最初の盤面が届くのを待っているところか。</summary>
    public bool NextGameStarting { get; private set; }

    /// <summary>この部屋で対局が始まった回数(続けて次の対局を始めたときも増える)。</summary>
    public int GameCount { get; private set; }

    public bool HasGame => _showGame && _snapshot?.View is not null;
    public PlayerView? View => _snapshot?.View;
    public int CurrentSeat => _snapshot?.CurrentSeat ?? 0;
    public TurnOptions? Turn => _sentTurn ? null : _snapshot?.Turn;
    public CallOptions? Call => _sentCall ? null : _snapshot?.Call;
    public bool IsRunning => _snapshot?.IsRunning ?? false;
    public RoundResult? RoundResult => _snapshot?.RoundResult;
    public bool IsResultReady => _snapshot?.IsResultReady ?? false;
    public IReadOnlyList<int> ScoresBeforeRound => _snapshot?.ScoresBeforeRound ?? [];

    /// <summary>この部屋で終わった対局の記録(スコアシート。古い順)。</summary>
    public IReadOnlyList<ScoreBookEntry> ScoreBook => _snapshot?.ScoreBook ?? [];

    /// <summary>この端末に保存したスコアシート(別の日に、部屋番号から前回の点を呼び出すため)。</summary>
    public ScoreSheetStore Sheets { get; } = new(storage);

    private string? _savedSheetKey;   // 最後に保存したスコアシート(部屋の番号と行の数)

    /// <summary>終局して新しい行が増えたスコアシートを、この端末に保存する(保存を待たない。失敗しても対局は続ける)。</summary>
    private void SaveScoreSheet(BattleSnapshot snapshot)
    {
        if (snapshot.FinalResult is null || snapshot.ScoreBook is not { Count: > 0 } entries || Room is not { } room) return;
        string key = room.Code + "#" + entries.Count;
        if (key == _savedSheetKey) return;
        _savedSheetKey = key;
        _ = SaveScoreSheetAsync(snapshot.ScoreBookLabel ?? room.ScoreBookLabel ?? room.Code, room.Code, entries);
    }

    private async Task SaveScoreSheetAsync(string label, string code, IReadOnlyList<ScoreBookEntry> entries)
    {
        try { await Sheets.SaveAsync(label, code, entries, DateTime.UtcNow); }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or NotSupportedException) { }
    }
    public GameResult? FinalResult => _snapshot?.FinalResult;
    public IReadOnlyList<string> Log => _snapshot?.Log ?? [];
    public EffectInfo? Effect { get; private set; }
    public bool SoundOn { get; set; } = true;
    public string? Error => _snapshot?.Error;
    public int Seed => _snapshot?.Seed ?? 0;
    public IReadOnlyList<string> SeatNames => _snapshot?.SeatNames is { Count: >= 3 } names ? names : GameSession.DefaultSeatNames;
    public DateTime? Deadline { get; private set; }
    public int TimeLimitSeconds => _snapshot?.TimeLimitSeconds ?? Room?.Settings.TimeLimitSeconds ?? 0;
    public bool WaitingForOthers => _sentReady || (_snapshot?.WaitingForOthers ?? false);
    public int BankMs => _snapshot?.BankMs ?? 0;
    public int BankSeconds => _snapshot?.BankSeconds ?? 0;
    public bool CanUseAiSupport => _snapshot?.AiSupport ?? AiSupport;

    /// <summary>自分の席が特別なオート(AI が代わりに打っている)なら、その設定(対局中だけ)。</summary>
    public ForcedAuto? Forced => _snapshot is { IsRunning: true } s ? s.Forced : null;

    /// <summary>管理者が対局を一時停止しているか(対局中で、終局していないときだけ)。</summary>
    public bool Paused => _snapshot is { IsRunning: true, Paused: true, FinalResult: null };

    /// <summary>対局を一時停止する・再開する(管理者だけ。サーバーが合言葉を確かめる)。</summary>
    public async Task SetPausedAsync(bool paused)
    {
        if (IsOwner && Room is not null && await OwnerKeyAsync() is { } key)
            await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.SetPaused, key, paused));
    }

    /// <summary>特別なオートを自分で解除する(解除できるときだけ。サーバーが断れば何も変わらない)。</summary>
    public async Task ReleaseForcedAutoAsync()
    {
        if (Room is not null) await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.ReleaseForcedAuto));
    }

    /// <summary>参加者(部屋の席の番号)を特別なオートにする・やめる(管理者だけ。null でやめる)。</summary>
    public async Task SetForcedAutoAsync(int seat, ForcedAuto? forced)
    {
        if (IsOwner && Room is not null && await OwnerKeyAsync() is { } key)
            await TrySendAsync(h => h.InvokeAsync<bool>(BattleHubNames.SetForcedAuto, key, seat, forced));
    }

    public void Submit(TurnAction action)
    {
        if (_hub is null || Turn is null) return;
        _sentTurn = true;   // 二度押し防止。次の画面が届いたら戻す
        Notify();
        _ = SendAsync(BattleHubNames.SubmitTurn, action);
    }

    public void Submit(CallDecision decision)
    {
        if (_hub is null || Call is null) return;
        _sentCall = true;
        Notify();
        _ = SendAsync(BattleHubNames.SubmitCall, decision);
    }

    public void NextRound()
    {
        if (_hub is null) return;
        _sentReady = true;
        Notify();
        _ = SendAsync(BattleHubNames.Ready, null);
    }

    /// <summary>対局をやめて部屋を出る(席は CPU が引き継ぐ)。</summary>
    public void Quit() => _ = LeaveRoomAsync();

    private async Task SendAsync(string method, object? arg)
    {
        try
        {
            if (arg is null) await _hub!.InvokeAsync(method);
            else await _hub!.InvokeAsync(method, arg);
        }
        catch (Exception)
        {
            // 送れなかったら、もう一度押せるようにする(つなぎ直すと最新の画面が届く)
            _sentTurn = _sentCall = _sentReady = false;
            Notify();
        }
    }

    /// <summary>名前を整える(空なら「ゲスト」、長すぎたら切る)。</summary>
    public static string RoomName(string? name) => BattleRoom.CleanName(name);

    private void Notify() => Changed?.Invoke();

    public async ValueTask DisposeAsync()
    {
        if (_hub is not null) await _hub.DisposeAsync();
    }
}
