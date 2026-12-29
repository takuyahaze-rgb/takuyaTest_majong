namespace Mahjong.Web.Game;

/// <summary>
/// 席を卓のどこに描くか。席 0(自分)は手前、4 人打ちは 1=右(下家)・2=奥(対面)・3=左(上家)。
/// 3 人打ちは対面がいないので、1=右(下家)・2=左(上家)にして奥を空ける。
/// </summary>
public static class SeatLayout
{
    /// <summary>描く位置の番号(0=手前、1=右、2=奥、3=左)。CSS の pos-0〜pos-3 に対応する。</summary>
    public static int Position(int seat, int playerCount) => playerCount == 3 && seat == 2 ? 3 : seat;

    /// <summary>自分から見た呼び名(下家・対面・上家)。</summary>
    public static string Name(int seat, int playerCount) => Position(seat, playerCount) switch
    {
        1 => "下家", 2 => "対面", 3 => "上家", _ => "",
    };
}
