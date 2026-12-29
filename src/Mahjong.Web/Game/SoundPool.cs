namespace Mahjong.Web.Game;

/// <summary>
/// <c>SoundPlayer</c> が使い回す音の部品(<c>&lt;audio&gt;</c>)の、空き・使用中の帳簿。
/// 空いている部品から使い、全部使っていたら、いちばん前に鳴らし始めた部品を使う(その音は途中で切れる)。
/// </summary>
/// <remarks>
/// 鳴らすたびに番号札(ticket)を渡し、鳴り終わった・鳴らせなかったの知らせは、その部品の今の札のものだけを受け付ける。
/// 前の音の「鳴り終わった」が、あとから入れた音を鳴らす前に届いても、あとの音を空きにしてしまわないため。
/// </remarks>
public sealed class SoundPool
{
    private readonly bool[] busy;
    private readonly long[] tickets;    // その部品の今の札(最後に入れた音)
    private readonly long[] started;    // その部品で鳴り始めた音の札
    private long next;

    public SoundPool(int size)
    {
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        busy = new bool[size];
        tickets = new long[size];
        started = new long[size];
    }

    public int Size => busy.Length;

    /// <summary>空いているか(使っていない)。</summary>
    public bool IsFree(int index) => !busy[index];

    /// <summary>その部品の今の音が、その札の音か(止めた・ほかの音に譲ったあとなら false)。</summary>
    public bool IsCurrent(int index, long ticket) => busy[index] && tickets[index] == ticket;

    /// <summary>音を鳴らす部品を選び、使用中にする。部品の番号と札を返す。</summary>
    public (int Index, long Ticket) Take()
    {
        int index = Array.IndexOf(busy, false);
        if (index < 0)
        {
            // 全部使っていたら、いちばん前に入れた音の部品
            index = 0;
            for (int i = 1; i < busy.Length; i++)
                if (tickets[i] < tickets[index]) index = i;
        }
        busy[index] = true;
        tickets[index] = ++next;
        return (index, next);
    }

    /// <summary>その札の音が鳴り始めた。</summary>
    public void Started(int index, long ticket)
    {
        if (tickets[index] == ticket) started[index] = ticket;
    }

    /// <summary>その札の音を鳴らせなかった。今の札なら空きに戻して true。</summary>
    public bool Release(int index, long ticket)
    {
        if (!busy[index] || tickets[index] != ticket) return false;
        busy[index] = false;
        return true;
    }

    /// <summary>部品の音が最後まで鳴った。今の札の音が鳴り終わったのなら空きに戻して true。</summary>
    public bool Ended(int index)
    {
        if (!busy[index] || started[index] != tickets[index]) return false;
        busy[index] = false;
        return true;
    }
}
