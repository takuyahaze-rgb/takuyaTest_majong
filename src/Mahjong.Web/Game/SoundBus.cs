namespace Mahjong.Web.Game;

/// <summary>
/// 対局中の音(掛け声・役の読み上げ・持ち時間の警告音・ヒロインの一言)を鳴らす窓口。
/// 実際に鳴らすのは画面にずっと置いてある <c>SoundPlayer</c>(<c>&lt;audio&gt;</c> を決まった数だけ使い回す)。
/// </summary>
/// <remarks>
/// 音ごとに新しい <c>&lt;audio autoplay&gt;</c> を作ると、iPhone(Safari)で次の 2 つが起きて鳴らなくなる。
/// ・画面を押した直後でない音(CPU のリーチ・ポン、役の読み上げなど)は自動再生を止められる
/// ・音の部品を作り続けると、しばらく遊んだあと(2 局目・2 回目の対局など)に鳴らなくなる
/// そこで、最初に画面を押したときに使い回す部品を「鳴らしてよい」状態にしておき(<see cref="Unlock"/>)、
/// そのあとは同じ部品で鳴らす。部品は数個を順番に使うので、続けて鳴っても前の音が途中で切れない。
/// </remarks>
public sealed class SoundBus
{
    /// <summary>鳴らす音(wwwroot からの相対パス)が来たとき。</summary>
    public event Action<string>? PlayRequested;

    /// <summary>画面が押されたとき(音を鳴らしてよい状態にする)。</summary>
    public event Action? UnlockRequested;

    /// <summary>鳴らしてよい状態にしたか。</summary>
    public bool IsUnlocked { get; private set; }

    /// <summary>音を鳴らす。</summary>
    public void Play(string src) => PlayRequested?.Invoke(src);

    /// <summary>
    /// 画面が押されたときに呼ぶ(押した処理の中で呼ぶこと。iPhone は、押した直後でないと鳴らしてよい状態にできない)。
    /// 一度だけ働く。
    /// </summary>
    public void Unlock()
    {
        if (IsUnlocked) return;
        IsUnlocked = true;
        UnlockRequested?.Invoke();
    }
}
