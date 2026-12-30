namespace Mahjong.Web.Game;

/// <summary>
/// 対局中に出せるスタンプ 1 つ。画像は images/stamps/{Id}.png(いまは文字だけの仮のスタンプ。tools/EffectGen -- --stamps で作る)。
/// 画像を差し替えるときは、同じ名前の透過 PNG(正方形でなくてもよい)を wwwroot/images/stamps/ と素材フォルダ mahjong_stamps/ に置く。
/// </summary>
/// <param name="Id">スタンプの ID(対戦サーバーに送る。英小文字・数字・_ だけ)。</param>
/// <param name="Text">スタンプの文字(仮の画像に描く文字。画像の代わりの説明にも使う)。</param>
/// <param name="Color">仮の画像の縁と文字の色(#rrggbb)。</param>
public sealed record Stamp(string Id, string Text, string Color)
{
    public string Image => $"images/stamps/{Id}.png";
}

public static class Stamps
{
    /// <summary>スタンプを出しておく時間(ミリ秒)。app.css の .seat-stamp のアニメーションと合わせる。</summary>
    public const int ShowMs = 3000;

    /// <summary>続けて出せるまでの間(ミリ秒)。連打で画面を埋めないようにする。対戦サーバーも同じ間で断る(BattleTiming.StampCooldownMs)。</summary>
    public const int CooldownMs = 4000;

    /// <summary>出せるスタンプ(パレットに並べる順。2 列 × 4 段)。</summary>
    public static readonly IReadOnlyList<Stamp> All =
    [
        new("hello", "よろしく！", "#4fa3e0"),
        new("nice", "ナイス！", "#f0a030"),
        new("thanks", "ありがとう", "#5cbf6a"),
        new("sorry", "ごめんね", "#9a7fd1"),
        new("yay", "やったー！", "#e8607a"),
        new("oops", "えぇ…", "#7f8fa6"),
        new("fight", "がんばる！", "#e2553a"),
        new("gg", "おつかれさま", "#3fb0a8"),
    ];

    /// <summary>ID からスタンプを探す(知らない ID なら null)。</summary>
    public static Stamp? Find(string? id) => All.FirstOrDefault(s => s.Id == id);
}

