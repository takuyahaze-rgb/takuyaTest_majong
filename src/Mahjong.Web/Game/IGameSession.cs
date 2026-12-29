using Mahjong.Core;
using Mahjong.Engine;

namespace Mahjong.Web.Game;

/// <summary>
/// 対局画面(Home)が見る対局の様子と操作。
/// ブラウザの中だけで動く対局(<see cref="GameSession"/>)と、サーバーで動く対戦(<see cref="BattleClient"/>)の両方がこれを満たし、
/// 同じ対局画面で遊べるようにする。席 0 は常に自分。
/// </summary>
public interface IGameSession
{
    /// <summary>状態が変わったときに呼ばれる(画面の再描画用)。</summary>
    event Action? Changed;

    /// <summary>対局画面を出すか(対局中、または終局の結果を表示中)。</summary>
    bool HasGame { get; }

    /// <summary>自分(席 0)から見た場の状況。</summary>
    PlayerView? View { get; }

    /// <summary>手番の席。</summary>
    int CurrentSeat { get; }

    /// <summary>自分の手番の入力待ちなら、その合法手。</summary>
    TurnOptions? Turn { get; }

    /// <summary>鳴き・ロンの入力待ちなら、その合法手。</summary>
    CallOptions? Call { get; }

    void Submit(TurnAction action);
    void Submit(CallDecision decision);

    bool IsRunning { get; }
    RoundResult? RoundResult { get; }
    bool IsResultReady { get; }
    IReadOnlyList<int> ScoresBeforeRound { get; }
    GameResult? FinalResult { get; }
    IReadOnlyList<string> Log { get; }
    EffectInfo? Effect { get; }
    bool SoundOn { get; set; }
    string? Error { get; }
    int Seed { get; }

    /// <summary>席 0〜3 の名前。</summary>
    IReadOnlyList<string> SeatNames { get; }

    /// <summary>入力の締め切り(制限時間が無いときは null)。</summary>
    DateTime? Deadline { get; }

    /// <summary>制限時間(秒。0 なら制限なし)。</summary>
    int TimeLimitSeconds { get; }

    /// <summary>持ち時間の残り(ミリ秒)。入力待ちの間は、締め切り(Deadline)を過ぎてから減っていく。対戦モードだけ。</summary>
    int BankMs { get; }

    /// <summary>持ち時間の設定(秒。0 なら持ち時間なし)。</summary>
    int BankSeconds { get; }

    /// <summary>AI サポートを使えるか(対戦モードでは、待機画面で選んだ人だけ)。</summary>
    bool CanUseAiSupport { get; }

    /// <summary>「次へ」を押して、ほかの人を待っているか(対戦モードだけ)。</summary>
    bool WaitingForOthers { get; }

    /// <summary>局の結果を閉じて次の局へ(対戦モードでは、全員が押したら進む)。</summary>
    void NextRound();

    /// <summary>対局をやめる。</summary>
    void Quit();
}
