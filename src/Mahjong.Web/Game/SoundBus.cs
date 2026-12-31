namespace Mahjong.Web.Game;

/// <summary>
/// 対局中の音(掛け声・役の読み上げ・持ち時間の警告音・ヒロインの一言)と BGM を鳴らす窓口。
/// 実際に鳴らすのは画面にずっと置いてある <c>SoundPlayer</c>(<c>&lt;audio&gt;</c> を決まった数だけ使い回す)。
/// </summary>
/// <remarks>
/// 音ごとに新しい <c>&lt;audio autoplay&gt;</c> を作ると、iPhone(Safari)で次の 2 つが起きて鳴らなくなる。
/// ・画面を押した直後でない音(CPU のリーチ・ポン、役の読み上げなど)は自動再生を止められる
/// ・音の部品を作り続けると、しばらく遊んだあと(2 局目・2 回目の対局など)に鳴らなくなる
/// そこで、画面を押したときに使い回す部品を「鳴らしてよい」状態にしておき(<see cref="OnTap"/>)、
/// そのあとは同じ部品で鳴らす。部品は数個を、空いているものから使うので、続けて鳴っても前の音が途中で切れない。
/// </remarks>
public sealed class SoundBus
{
    /// <summary>鳴らす音が来たとき。</summary>
    public event Action<SoundRequest>? PlayRequested;

    /// <summary>鳴らしている音を止めるとき(<see cref="Play"/> が返した番号)。</summary>
    public event Action<long>? StopRequested;

    private long nextId;

    /// <summary>画面が押されたとき(押した処理の中で呼ばれる。音を鳴らしてよい状態にする・止まった BGM を流し直す)。</summary>
    public event Action? Tapped;

    /// <summary>流す BGM が変わったとき(null なら止める)。</summary>
    public event Action<string?>? BgmChanged;

    /// <summary>いま流している BGM(wwwroot からの相対パス。流していなければ null)。</summary>
    public string? Bgm { get; private set; }

    /// <summary>
    /// 音(wwwroot からの相対パス)を鳴らし、止めるときに使う番号を返す。
    /// <paramref name="ended"/> は最後まで鳴ったときに呼ぶ(鳴らせなかった・止めた・ほかの音に部品を譲ったときは呼ばない)。
    /// </summary>
    public long Play(string src, Action? ended = null)
    {
        var request = new SoundRequest(++nextId, src, ended);
        PlayRequested?.Invoke(request);
        return request.Id;
    }

    /// <summary>鳴らしている音を止める(もう鳴り終わっていれば何もしない)。</summary>
    public void Stop(long id) => StopRequested?.Invoke(id);

    /// <summary>
    /// 流す BGM を決める(null なら止める)。同じ曲なら何もしない(最初からにはしない)。
    /// 曲は最後まで流れたら最初に戻って繰り返す。
    /// </summary>
    public void SetBgm(string? src)
    {
        if (Bgm == src) return;
        Bgm = src;
        BgmChanged?.Invoke(src);
    }

    /// <summary>
    /// 画面が押されたときに呼ぶ(押した処理の中で呼ぶこと。iPhone は、押した直後でないと鳴らしてよい状態にできない)。
    /// 鳴らしてよい状態にできるまで(1 回目が失敗しても)押すたびに試す。
    /// </summary>
    public void OnTap() => Tapped?.Invoke();

    /// <summary>ページから離れた(ほかのタブ・アプリに移った)ので BGM を止めた、という知らせ(画面は BGM を OFF にしてボタンも OFF にする)。</summary>
    public event Action? LeftPage;

    /// <summary>ページから離れて BGM が止まったことを知らせる。</summary>
    public void OnLeftPage() => LeftPage?.Invoke();
}

/// <summary>鳴らす音 1 つ。<paramref name="Id"/> は止めるときの番号、<paramref name="Ended"/> は最後まで鳴ったときに呼ぶもの。</summary>
public sealed record SoundRequest(long Id, string Src, Action? Ended);
