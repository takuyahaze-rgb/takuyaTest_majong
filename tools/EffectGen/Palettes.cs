using System.Drawing;
using Mahjong.Web.Game;

/// <summary>帯の演出画像の色。</summary>
/// <param name="Glow">文字の外側の光(薄い色を重ねる)。</param>
/// <param name="Edge">文字の外側の縁取り。</param>
/// <param name="Fill">文字の中身のグラデーション(上から下)。</param>
/// <param name="FillPositions">グラデーションの位置(null なら等間隔)。</param>
/// <param name="Flare">帯の上下の光の線(5 色)。</param>
/// <param name="Chip">散らすきらめきの色。</param>
/// <param name="ChipScale">きらめきの量(1 が普通)。</param>
record Palette(Color Glow, Color Edge, Color[] Fill, float[]? FillPositions, Color[] Flare, Color Chip, int ChipScale = 1);

static class Palettes
{
    /// <summary>金とオレンジ(バトルスタート・1〜2 翻の役・ドラ)。</summary>
    public static readonly Palette Normal = new(
        Color.FromArgb(26, 255, 120, 20),
        Color.FromArgb(255, 70, 10, 8),
        [Color.FromArgb(255, 255, 246, 170), Color.FromArgb(255, 255, 196, 40), Color.FromArgb(255, 245, 100, 20), Color.FromArgb(255, 200, 30, 20)],
        [0f, 0.35f, 0.7f, 1f],
        [Color.FromArgb(0, 255, 160, 40), Color.FromArgb(255, 255, 200, 80), Color.FromArgb(255, 255, 240, 200), Color.FromArgb(255, 255, 160, 40), Color.FromArgb(0, 255, 120, 20)],
        Color.FromArgb(255, 220, 150));

    /// <summary>ピンクと紫(3 翻以上の役)。</summary>
    public static readonly Palette High = new(
        Color.FromArgb(28, 255, 60, 200),
        Color.FromArgb(255, 60, 6, 50),
        [Color.FromArgb(255, 255, 236, 250), Color.FromArgb(255, 255, 140, 215), Color.FromArgb(255, 225, 60, 180), Color.FromArgb(255, 130, 30, 170)],
        [0f, 0.35f, 0.7f, 1f],
        [Color.FromArgb(0, 255, 80, 200), Color.FromArgb(255, 255, 140, 230), Color.FromArgb(255, 255, 230, 250), Color.FromArgb(255, 200, 100, 255), Color.FromArgb(0, 160, 60, 255)],
        Color.FromArgb(255, 190, 240), ChipScale: 2);

    /// <summary>虹色(役満)。</summary>
    public static readonly Palette Yakuman = new(
        Color.FromArgb(34, 255, 230, 120),
        Color.FromArgb(255, 40, 8, 60),
        [Color.FromArgb(255, 255, 120, 120), Color.FromArgb(255, 255, 220, 60), Color.FromArgb(255, 110, 230, 120), Color.FromArgb(255, 80, 180, 255), Color.FromArgb(255, 200, 100, 255)],
        null,
        [Color.FromArgb(0, 255, 80, 80), Color.FromArgb(255, 255, 220, 60), Color.FromArgb(255, 120, 255, 160), Color.FromArgb(255, 100, 180, 255), Color.FromArgb(0, 210, 100, 255)],
        Color.FromArgb(255, 250, 200), ChipScale: 3);

    /// <summary>白から金、赤(満貫・跳満などの点数の区切り)。</summary>
    public static readonly Palette Limit = new(
        Color.FromArgb(30, 255, 40, 30),
        Color.FromArgb(255, 100, 0, 0),
        [Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 255, 236, 120), Color.FromArgb(255, 255, 170, 30), Color.FromArgb(255, 230, 70, 10)],
        [0f, 0.3f, 0.65f, 1f],
        [Color.FromArgb(0, 255, 60, 30), Color.FromArgb(255, 255, 120, 60), Color.FromArgb(255, 255, 250, 220), Color.FromArgb(255, 255, 120, 60), Color.FromArgb(0, 255, 60, 30)],
        Color.FromArgb(255, 230, 160), ChipScale: 2);

    public static Palette For(YakuTier tier) => tier switch
    {
        YakuTier.High => High,
        YakuTier.Yakuman => Yakuman,
        YakuTier.Limit => Limit,
        _ => Normal,
    };
}
