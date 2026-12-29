namespace Mahjong.Web.Game;

/// <summary>
/// <c>SoundPlayer</c> の BGM 用の部品(<c>&lt;audio&gt;</c>)の帳簿。場面ごとの曲を別の部品に入れておき、
/// 場面が戻ったら同じ部品の続きから流す(対局 → 計算画面 → 対局 と切り替えても、対局の曲が最初からにならない)。
/// 部品が足りなければ、いちばん前に使った部品に新しい曲を入れる。
/// </summary>
public sealed class BgmDeck
{
    private readonly string?[] sources;
    private readonly long[] used;
    private long clock;

    public BgmDeck(int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        sources = new string?[size];
        used = new long[size];
    }

    public int Size => sources.Length;

    /// <summary>いま流している部品(止めていれば null)。</summary>
    public int? Active { get; private set; }

    /// <summary>その部品に入っている曲(まだ入れていなければ null)。</summary>
    public string? SourceOf(int index) => sources[index];

    /// <summary>
    /// その曲を流す部品を選ぶ。もう入っている部品があればそれ(<c>Load</c> は false。続きから流す)、
    /// 無ければ空いている部品か、いちばん前に使った部品に入れる(<c>Load</c> は true。最初から流す)。
    /// </summary>
    public (int Index, bool Load) Select(string src)
    {
        int index = Array.IndexOf(sources, src);
        bool load = index < 0;
        if (load)
        {
            index = Array.IndexOf(sources, null);
            if (index < 0)
            {
                index = 0;
                for (int i = 1; i < sources.Length; i++)
                    if (used[i] < used[index]) index = i;
            }
            sources[index] = src;
        }
        used[index] = ++clock;
        Active = index;
        return (index, load);
    }

    /// <summary>BGM を止めた(部品の曲はそのまま残すので、次に同じ曲を選ぶと続きから流れる)。</summary>
    public void Stop() => Active = null;
}
