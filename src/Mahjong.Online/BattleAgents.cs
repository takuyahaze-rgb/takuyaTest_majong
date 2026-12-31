using Mahjong.Core;

namespace Mahjong.Online;

/// <summary>
/// 対局を一時停止するための関所(局の結果を表示している間、次の局へ進まないようにする)。
/// </summary>
public sealed class RoomGate
{
    private readonly object _lock = new();
    private TaskCompletionSource? _tcs;

    public Task WaitAsync()
    {
        lock (_lock) return _tcs?.Task ?? Task.CompletedTask;
    }

    public void Close()
    {
        lock (_lock) _tcs ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public void Open()
    {
        TaskCompletionSource? tcs;
        lock (_lock) { tcs = _tcs; _tcs = null; }
        tcs?.TrySetResult();
    }
}

/// <summary>サーバーの CPU。打牌の前に少し間をあけ、打牌の流れが目で追えるようにする。</summary>
internal sealed class RoomCpuAgent(IPlayerAgent inner, BattleRoom room) : IPlayerAgent
{
    /// <summary>考える AI(管理者が対局中に CPU の強さを変えたら、次の問い合わせから入れ替えた AI が考える。AI は場面ごとに考えるので途中で替えてよい)。</summary>
    public IPlayerAgent Inner { get; set; } = inner;

    public async Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options)
    {
        await room.Gate.WaitAsync();
        room.CaptureViews();
        await Task.Delay(room.Timing.CpuDelayMs, room.Token);
        return await Inner.ChooseTurnActionAsync(view, options);
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await room.Gate.WaitAsync();
        room.Token.ThrowIfCancellationRequested();
        var decision = await Inner.ChooseCallAsync(view, options);
        // ポン・チー・カン・ロンをするときは間をあけてから(パスはすぐ)
        if (decision.Type != CallType.Pass) await Task.Delay(room.Timing.CpuDelayMs, room.Token);
        return decision;
    }
}

/// <summary>
/// 人間の席を担当する、サーバー上の代理プレイヤー。エンジンからの問い合わせを、ブラウザからの操作が届くまで保留する。
/// 制限時間を過ぎたら自動で打ち(打牌はツモ切り、鳴き・ロンはパス)、切断中は CPU が代わりに打つ。
/// リーチ中にツモ切りしかできないときは自動でツモ切りする。
/// </summary>
public sealed class RemotePlayerAgent(BattleRoom room, BattleMember member, IPlayerAgent cpu) : IPlayerAgent
{
    private readonly object _lock = new();
    private TaskCompletionSource<TurnAction>? _turn;
    private TaskCompletionSource<CallDecision>? _call;
    private PlayerView? _view;

    /// <summary>手番の入力待ちなら、その合法手。</summary>
    public TurnOptions? PendingTurn { get; private set; }

    /// <summary>鳴き・ロンの入力待ちなら、その合法手。</summary>
    public CallOptions? PendingCall { get; private set; }

    /// <summary>入力待ちの締め切り(制限なしなら null)。</summary>
    public DateTime? Deadline { get; private set; }

    public async Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options)
    {
        await room.Gate.WaitAsync();
        room.CaptureViews();
        if (AutoTsumogiri(view, options) is { } auto)
        {
            room.Broadcast();
            await Task.Delay(room.Timing.AutoDiscardDelayMs, room.Token);
            return auto;
        }
        if (!member.IsConnected)
        {
            await Task.Delay(room.Timing.CpuDelayMs, room.Token);
            return await cpu.ChooseTurnActionAsync(view, options);
        }

        var tcs = new TaskCompletionSource<TurnAction>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _turn = tcs;
            _view = view;
            PendingTurn = options;
            Deadline = DeadlineFromNow();
        }
        room.Broadcast();
        try
        {
            return await WaitAsync(tcs.Task, () => TimeoutTurn(options));
        }
        finally
        {
            lock (_lock) { _turn = null; PendingTurn = null; Deadline = null; }
            room.Broadcast();
        }
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await room.Gate.WaitAsync();
        room.CaptureViews();
        if (!member.IsConnected)
        {
            var decision = await cpu.ChooseCallAsync(view, options);
            if (decision.Type != CallType.Pass) await Task.Delay(room.Timing.CpuDelayMs, room.Token);
            return decision;
        }

        var tcs = new TaskCompletionSource<CallDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _call = tcs;
            _view = view;
            PendingCall = options;
            Deadline = DeadlineFromNow();
        }
        room.Broadcast();
        try
        {
            return await WaitAsync(tcs.Task, () => CallDecision.Pass);
        }
        finally
        {
            lock (_lock) { _call = null; PendingCall = null; Deadline = null; }
            room.Broadcast();
        }
    }

    /// <summary>ブラウザからの手番の操作。合法手でなければ無視する。</summary>
    /// <returns>受け付けたか。</returns>
    public bool Submit(TurnAction action)
    {
        lock (_lock)
        {
            return PendingTurn is { } o && IsLegal(o, action) && _turn?.TrySetResult(action) == true;
        }
    }

    /// <summary>ブラウザからの鳴き・ロンの操作。合法手でなければ無視する。</summary>
    /// <returns>受け付けたか。</returns>
    public bool Submit(CallDecision decision)
    {
        lock (_lock)
        {
            return PendingCall is { } o && IsLegal(o, decision) && _call?.TrySetResult(decision) == true;
        }
    }

    /// <summary>切断したときに、待っている問い合わせを CPU に任せる。</summary>
    public void TakeOverByCpu()
    {
        TaskCompletionSource<TurnAction>? turn;
        TaskCompletionSource<CallDecision>? call;
        TurnOptions? turnOptions;
        CallOptions? callOptions;
        PlayerView? view;
        lock (_lock) { turn = _turn; call = _call; turnOptions = PendingTurn; callOptions = PendingCall; view = _view; }
        if (view is null) return;
        if (turn is not null && turnOptions is not null)
            _ = cpu.ChooseTurnActionAsync(view, turnOptions).ContinueWith(t => turn.TrySetResult(t.Result), TaskContinuationOptions.OnlyOnRanToCompletion);
        if (call is not null && callOptions is not null)
            _ = cpu.ChooseCallAsync(view, callOptions).ContinueWith(t => call.TrySetResult(t.Result), TaskContinuationOptions.OnlyOnRanToCompletion);
    }

    /// <summary>対局をやめるときに、待っている問い合わせを打ち切る。</summary>
    public void Cancel()
    {
        lock (_lock) { _turn?.TrySetCanceled(); _call?.TrySetCanceled(); }
    }

    private DateTime? DeadlineFromNow()
    {
        int ms = room.Timing.TimeLimitMs(room.Settings);
        return ms > 0 ? DateTime.UtcNow.AddMilliseconds(ms) : null;
    }

    /// <summary>
    /// 操作が届くか、制限時間と持ち時間が過ぎるまで待つ。過ぎたら <paramref name="onTimeout"/> の手にする。
    /// 1 手の制限時間を超えて考えた分は、持ち時間から減らす。
    /// </summary>
    private async Task<T> WaitAsync<T>(Task<T> input, Func<T> onTimeout)
    {
        int limitMs = room.Timing.TimeLimitMs(room.Settings);
        if (limitMs <= 0) return await input.WaitAsync(room.Token);
        var started = DateTime.UtcNow;
        var timeout = Task.Delay(limitMs + member.BankMs + room.Timing.TimeLimitGraceMs, room.Token);
        var done = await Task.WhenAny(input, timeout);
        room.Token.ThrowIfCancellationRequested();
        int overMs = (int)(DateTime.UtcNow - started).TotalMilliseconds - limitMs;
        if (overMs > 0) member.BankMs = Math.Max(0, member.BankMs - overMs);
        if (done != input) member.BankMs = 0;   // 時間切れなら持ち時間は使い切った
        return done == input ? await input : onTimeout();
    }

    /// <summary>時間切れの打牌: ツモ牌を捨てる(ツモ牌が無い・捨てられないときは最後の牌)。</summary>
    public static TurnAction TimeoutTurn(TurnOptions o) =>
        TurnAction.Discard(o.DrawnTile is Tile d && o.Discards.Any(t => t.Id == d.Id) ? d : o.Discards[^1]);

    /// <summary>リーチ中にツモ切りしかできないときの自動ツモ切り(できなければ null)。</summary>
    public static TurnAction? AutoTsumogiri(PlayerView view, TurnOptions options)
    {
        if (!view.IsRiichi || options.CanTsumo || options.CanKita || options.AnkanKinds.Count > 0 || options.KakanKinds.Count > 0) return null;
        if (options.DrawnTile is not Tile drawn || !options.Discards.Any(t => t.Id == drawn.Id)) return null;
        return TurnAction.Discard(drawn);
    }

    public static bool IsLegal(TurnOptions o, TurnAction a) => a.Type switch
    {
        TurnActionType.Discard => a.Tile is Tile t && o.Discards.Any(d => d.Id == t.Id)
            && (!a.Riichi || o.RiichiDiscards.Any(r => r.Kind == t.Kind)),
        TurnActionType.Tsumo => o.CanTsumo,
        TurnActionType.Ankan => o.AnkanKinds.Contains(a.Kind),
        TurnActionType.Kakan => o.KakanKinds.Contains(a.Kind),
        TurnActionType.KyuushuKyuuhai => o.CanKyuushu,
        TurnActionType.Kita => o.CanKita,   // 3 人打ちの北抜き
        _ => false,
    };

    public static bool IsLegal(CallOptions o, CallDecision d) => d.Type switch
    {
        CallType.Pass => true,
        CallType.Ron => o.CanRon,
        CallType.Pon => o.CanPon && d.Tiles is null,
        CallType.Daiminkan => o.CanDaiminkan,
        CallType.Chi => d.Tiles is { Count: 2 } tiles && o.ChiCandidates.Any(c => c.Select(t => t.Id).Order().SequenceEqual(tiles.Select(t => t.Id).Order())),
        _ => false,
    };
}
