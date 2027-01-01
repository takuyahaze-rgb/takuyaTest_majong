using Mahjong.AI;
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
        await room.DelayAsync(room.Timing.CpuDelayMs);   // 一時停止している間は数えない
        var action = await Inner.ChooseTurnActionAsync(view, options);
        await room.WaitResumedAsync();   // 考えている間に止めたら、再開するまで打たない
        return action;
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await room.Gate.WaitAsync();
        room.Token.ThrowIfCancellationRequested();
        await room.WaitResumedAsync();
        var decision = await Inner.ChooseCallAsync(view, options);
        // ポン・チー・カン・ロンをするときは間をあけてから(パスはすぐ)
        if (decision.Type != CallType.Pass) await room.DelayAsync(room.Timing.CpuDelayMs);
        await room.WaitResumedAsync();
        return decision;
    }
}

/// <summary>
/// 人間の席を担当する、サーバー上の代理プレイヤー。エンジンからの問い合わせを、ブラウザからの操作が届くまで保留する。
/// 制限時間を過ぎたら自動で打ち(打牌はツモ切り、鳴き・ロンはパス)、切断中は CPU が代わりに打つ。
/// リーチ中にツモ切りしかできないときは自動でツモ切りする。
/// </summary>
public sealed class RemotePlayerAgent(BattleRoom room, BattleMember member, IPlayerAgent cpu, Func<AiLevel, IPlayerAgent>? createAi = null) : IPlayerAgent
{
    private readonly object _lock = new();
    private readonly Dictionary<AiLevel, IPlayerAgent> _autoAis = new();   // 特別なオートで打つ AI(強さごとに 1 つ作って使い回す)

    /// <summary>特別なオートで打つ AI(作れなければ切断したときの CPU)。</summary>
    private IPlayerAgent ForcedAi(ForcedAuto forced)
    {
        var level = (AiLevel)Math.Clamp(forced.Level, 1, 5);
        if (createAi is null) return cpu;
        lock (_autoAis)
        {
            if (!_autoAis.TryGetValue(level, out var ai)) _autoAis[level] = ai = createAi(level);
            return ai;
        }
    }
    private TaskCompletionSource<TurnAction>? _turn;
    private TaskCompletionSource<CallDecision>? _call;
    private PlayerView? _view;

    /// <summary>手番の入力待ちなら、その合法手。</summary>
    public TurnOptions? PendingTurn { get; private set; }

    /// <summary>鳴き・ロンの入力待ちなら、その合法手。</summary>
    public CallOptions? PendingCall { get; private set; }

    private DateTime? _deadline;   // 入力待ちを始めたときの締め切り
    private long _pausedAtStart;   // 入力待ちを始めたときの、止まっていた時間の合計

    /// <summary>入力待ちの締め切り(制限なしなら null)。一時停止していた分だけ後ろにずらす。</summary>
    public DateTime? Deadline
    {
        get
        {
            DateTime? d; long p0;
            lock (_lock) { d = _deadline; p0 = _pausedAtStart; }
            return d?.AddMilliseconds(room.PausedTotalMs() - p0);
        }
    }

    public async Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options)
    {
        await room.Gate.WaitAsync();
        await room.WaitResumedAsync();
        room.CaptureViews();
        if (AutoTsumogiri(view, options) is { } auto)
        {
            room.Broadcast();
            await room.DelayAsync(room.Timing.AutoDiscardDelayMs);
            return auto;
        }
        if (!member.IsConnected)
        {
            await room.DelayAsync(room.Timing.CpuDelayMs);
            var a = await cpu.ChooseTurnActionAsync(view, options);
            await room.WaitResumedAsync();
            return a;
        }
        if (member.Forced is { } forced)
        {
            // 特別なオート: AI が代わりに打つ(CPU と同じく 1 秒おいてから)
            await room.DelayAsync(room.Timing.CpuDelayMs);
            var a = await ForcedAi(forced).ChooseTurnActionAsync(view, options);
            await room.WaitResumedAsync();
            return a;
        }

        var tcs = new TaskCompletionSource<TurnAction>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _turn = tcs;
            _view = view;
            PendingTurn = options;
            SetDeadlineLocked();
        }
        room.Broadcast();
        try
        {
            var (action, timedOut) = await WaitAsync(tcs.Task, () => TimeoutTurn(options));
            if (!timedOut) member.TimeoutTurns = 0;
            else if (++member.TimeoutTurns >= ForcedAuto.TimeoutTurnsToCpu) room.ForceAutoByTimeout(member);   // 時間切れのツモ切りが続いたら CPU に切り替える
            return action;
        }
        finally
        {
            lock (_lock) { _turn = null; PendingTurn = null; _deadline = null; }
            room.Broadcast();
        }
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await room.Gate.WaitAsync();
        await room.WaitResumedAsync();
        room.CaptureViews();
        if (!member.IsConnected || member.Forced is not null)
        {
            var ai = member.IsConnected && member.Forced is { } forced ? ForcedAi(forced) : cpu;
            var decision = await ai.ChooseCallAsync(view, options);
            if (decision.Type != CallType.Pass) await room.DelayAsync(room.Timing.CpuDelayMs);
            await room.WaitResumedAsync();
            return decision;
        }

        var tcs = new TaskCompletionSource<CallDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_lock)
        {
            _call = tcs;
            _view = view;
            PendingCall = options;
            SetDeadlineLocked();
        }
        room.Broadcast();
        try
        {
            var (decision, timedOut) = await WaitAsync(tcs.Task, () => CallDecision.Pass);
            if (!timedOut) member.TimeoutTurns = 0;   // 自分で操作した(鳴き・ロンの時間切れは数えない)
            return decision;
        }
        finally
        {
            lock (_lock) { _call = null; PendingCall = null; _deadline = null; }
            room.Broadcast();
        }
    }

    /// <summary>ブラウザからの手番の操作。合法手でなければ無視する。</summary>
    /// <returns>受け付けたか。</returns>
    public bool Submit(TurnAction action)
    {
        if (room.IsPaused) return false;   // 一時停止している間は操作を受け付けない
        lock (_lock)
        {
            return PendingTurn is { } o && IsLegal(o, action) && _turn?.TrySetResult(action) == true;
        }
    }

    /// <summary>ブラウザからの鳴き・ロンの操作。合法手でなければ無視する。</summary>
    /// <returns>受け付けたか。</returns>
    public bool Submit(CallDecision decision)
    {
        if (room.IsPaused) return false;
        lock (_lock)
        {
            return PendingCall is { } o && IsLegal(o, decision) && _call?.TrySetResult(decision) == true;
        }
    }

    /// <summary>切断したときに、待っている問い合わせを CPU に任せる。</summary>
    public void TakeOverByCpu() => TakeOverBy(cpu, 0);

    /// <summary>特別なオートにしたときに、待っている問い合わせを AI に任せる(CPU と同じく 1 秒おいてから)。</summary>
    public void TakeOverByForced()
    {
        if (member.Forced is { } forced) TakeOverBy(ForcedAi(forced), room.Timing.CpuDelayMs);
    }

    private void TakeOverBy(IPlayerAgent ai, int delayMs)
    {
        TaskCompletionSource<TurnAction>? turn;
        TaskCompletionSource<CallDecision>? call;
        TurnOptions? turnOptions;
        CallOptions? callOptions;
        PlayerView? view;
        lock (_lock) { turn = _turn; call = _call; turnOptions = PendingTurn; callOptions = PendingCall; view = _view; }
        if (view is null) return;
        if (turn is not null && turnOptions is not null)
            _ = Task.Run(async () =>
            {
                if (delayMs > 0) await room.DelayAsync(delayMs);
                var a = await ai.ChooseTurnActionAsync(view, turnOptions);
                await room.WaitResumedAsync();   // 一時停止している間は打たない
                turn.TrySetResult(a);
            });
        if (call is not null && callOptions is not null)
            _ = Task.Run(async () =>
            {
                var d = await ai.ChooseCallAsync(view, callOptions);
                await room.WaitResumedAsync();
                call.TrySetResult(d);
            });
    }

    /// <summary>対局をやめるときに、待っている問い合わせを打ち切る。</summary>
    public void Cancel()
    {
        lock (_lock) { _turn?.TrySetCanceled(); _call?.TrySetCanceled(); }
    }

    private void SetDeadlineLocked()
    {
        int ms = room.Timing.TimeLimitMs(room.Settings);
        _deadline = ms > 0 ? DateTime.UtcNow.AddMilliseconds(ms) : null;
        _pausedAtStart = room.PausedTotalMs();
    }

    /// <summary>
    /// 操作が届くか、制限時間と持ち時間が過ぎるまで待つ。過ぎたら <paramref name="onTimeout"/> の手にする。
    /// 1 手の制限時間を超えて考えた分は、持ち時間から減らす。一時停止している間は時間を数えない。
    /// </summary>
    private async Task<(T Value, bool TimedOut)> WaitAsync<T>(Task<T> input, Func<T> onTimeout)
    {
        int limitMs = room.Timing.TimeLimitMs(room.Settings);
        if (limitMs <= 0) return (await input.WaitAsync(room.Token), false);
        var started = DateTime.UtcNow;
        long p0 = room.PausedTotalMs();
        long ActiveMs() => (long)(DateTime.UtcNow - started).TotalMilliseconds - (room.PausedTotalMs() - p0);
        long totalMs = limitMs + member.BankMs + room.Timing.TimeLimitGraceMs;
        while (!input.IsCompleted)
        {
            room.Token.ThrowIfCancellationRequested();
            bool paused = room.IsPaused;
            long left = totalMs - ActiveMs();
            if (left <= 0 && !paused) break;
            // 止まっている間は再開を待ち、動いていれば残りの時間だけ待つ(その間に止めても、待ち終わったら数え直す)
            var wait = paused ? room.WaitResumedAsync() : Task.Delay((int)Math.Max(1, left), room.Token);
            await Task.WhenAny(input, wait);
        }
        room.Token.ThrowIfCancellationRequested();
        bool done = input.IsCompleted;
        long overMs = ActiveMs() - limitMs;
        if (overMs > 0) member.BankMs = (int)Math.Max(0, member.BankMs - overMs);
        if (!done) member.BankMs = 0;   // 時間切れなら持ち時間は使い切った
        return done ? (await input, false) : (onTimeout(), true);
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
