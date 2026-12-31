using Mahjong.Core;

namespace Mahjong.Web.Game;

/// <summary>
/// 対局を一時停止するための関所。閉じている間、エージェントは開くまで待つ
/// (局の結果を表示している間、次の局が進まないようにする)。
/// </summary>
public sealed class Gate
{
    private TaskCompletionSource? _tcs;

    public Task WaitAsync() => _tcs?.Task ?? Task.CompletedTask;

    public void Close() => _tcs ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Open()
    {
        var tcs = _tcs;
        _tcs = null;
        tcs?.TrySetResult();
    }
}

/// <summary>
/// ブラウザの人間プレイヤー。エンジンからの問い合わせを TaskCompletionSource で保留し、
/// 牌やボタンのタップで完了させる。
/// リーチ中は、ツモ和了も暗槓もできなければ自動でツモ切りする(<paramref name="autoDiscardDelayMs"/> だけ待ってから)。
/// </summary>
public sealed class WebHumanAgent(Gate gate, Func<int>? autoDiscardDelayMs = null, CancellationToken token = default) : IPlayerAgent
{
    private TaskCompletionSource<TurnAction>? _turn;
    private TaskCompletionSource<CallDecision>? _call;

    /// <summary>入力待ちの状態が変わったときに呼ばれる(画面の再描画用)。</summary>
    public event Action? Changed;

    /// <summary>手番の入力待ち中なら、その合法手。</summary>
    public TurnOptions? Turn { get; private set; }

    /// <summary>鳴き・ロンの入力待ち中なら、その合法手。</summary>
    public CallOptions? Call { get; private set; }

    public async Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options)
    {
        await gate.WaitAsync();
        if (AutoTsumogiri(view, options) is { } auto)
        {
            // ツモ牌を少し見せてから捨てる。対局をやめたら TaskCanceledException で止まる
            await Task.Delay(autoDiscardDelayMs?.Invoke() ?? 0, token);
            return auto;
        }
        _turn = new TaskCompletionSource<TurnAction>(TaskCreationOptions.RunContinuationsAsynchronously);
        Turn = options;
        Changed?.Invoke();
        try { return await _turn.Task; }
        finally { Turn = null; Changed?.Invoke(); }
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await gate.WaitAsync();
        _call = new TaskCompletionSource<CallDecision>(TaskCreationOptions.RunContinuationsAsynchronously);
        Call = options;
        Changed?.Invoke();
        try { return await _call.Task; }
        finally { Call = null; Changed?.Invoke(); }
    }

    /// <summary>
    /// リーチ中に自動で行うツモ切り。ツモ和了・暗槓・加槓・北抜きのどれかができるときは、
    /// 人に選ばせるため null を返す(手番のポップアップに「ツモ」「暗槓」などが出て、ツモ切りはツモった牌をタップする)。
    /// </summary>
    public static TurnAction? AutoTsumogiri(PlayerView view, TurnOptions options)
    {
        if (!view.IsRiichi || options.CanTsumo || options.CanKita || options.AnkanKinds.Count > 0 || options.KakanKinds.Count > 0) return null;
        if (options.DrawnTile is not Tile drawn || !options.Discards.Any(t => t.Id == drawn.Id)) return null;
        return TurnAction.Discard(drawn);
    }

    /// <summary>
    /// 手番の操作。今の手番でできない操作は無視する(北抜き・暗槓のボタンを 2 回続けて押したときなど、
    /// 前の画面の操作が嶺上牌をツモった次の手番に届くことがある。そのまま渡すとエンジンが合法手でないとして対局を止めてしまう)。
    /// </summary>
    public void Submit(TurnAction action)
    {
        if (Turn is { } o && Mahjong.Online.RemotePlayerAgent.IsLegal(o, action)) _turn?.TrySetResult(action);
    }

    /// <summary>鳴き・ロンの操作。今の問い合わせでできない操作は無視する。</summary>
    public void Submit(CallDecision decision)
    {
        if (Call is { } o && Mahjong.Online.RemotePlayerAgent.IsLegal(o, decision)) _call?.TrySetResult(decision);
    }

    /// <summary>対局をやめるときに、待っている問い合わせを打ち切る。</summary>
    public void Cancel()
    {
        _turn?.TrySetCanceled();
        _call?.TrySetCanceled();
    }
}

/// <summary>
/// CPU。打牌・鳴き(ポン・チー・カン・ロン)の前に間(既定 1 秒)をあけ、画面が固まらず、打牌の流れが目で追えるようにする。
/// </summary>
public sealed class CpuAgent(IPlayerAgent inner, Gate gate, Func<int> delayMs, CancellationToken token) : IPlayerAgent
{
    /// <summary>考える AI(管理者が対局中に CPU の強さを変えたら入れ替える。AI は場面ごとに考えるので途中で替えてよい)。</summary>
    public IPlayerAgent Inner { get; set; } = inner;

    public async Task<TurnAction> ChooseTurnActionAsync(PlayerView view, TurnOptions options)
    {
        await gate.WaitAsync();
        await Task.Delay(delayMs(), token);   // 対局をやめたら TaskCanceledException で止まる
        return await Inner.ChooseTurnActionAsync(view, options);
    }

    public async Task<CallDecision> ChooseCallAsync(PlayerView view, CallOptions options)
    {
        await gate.WaitAsync();
        token.ThrowIfCancellationRequested();
        await Task.Yield();
        var decision = await Inner.ChooseCallAsync(view, options);
        // ポン・チー・カン・ロンをするときは 1 秒待ってから(パスはすぐ。待つと鳴けることが分かってしまい、対局も遅くなる)
        if (decision.Type != CallType.Pass) await Task.Delay(delayMs(), token);
        return decision;
    }
}

/// <summary>関数でイベントを受け取る観測者。</summary>
public sealed class DelegateObserver(Action<Mahjong.Engine.GameEvent> handler) : Mahjong.Engine.IGameObserver
{
    public void OnEvent(Mahjong.Engine.GameEvent e) => handler(e);
}
