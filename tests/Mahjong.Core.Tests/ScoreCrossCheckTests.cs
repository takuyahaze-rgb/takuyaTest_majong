using Mahjong.Core;

namespace Mahjong.Core.Tests;

/// <summary>符・翻の数え方で間違えやすい手を、点数表どおりに計算できるか確かめる。</summary>
public class ScoreCrossCheckTests
{
    private static ScoreResult S(string closed, string win, bool tsumo = false, bool riichi = false, string melds = "",
        TileKind seat = TileKind.South) => TestHands.Score(TestHands.Ctx(closed, win, tsumo, riichi, melds, seat));

    [Fact]
    public void 字牌の単騎待ちと么九牌の暗刻() =>
        Assert.Equal((1, 50, 1600), Han(S("111m234p567s789s5z", "5z", riichi: true)));

    [Fact]
    public void シャンポン待ちのロンは明刻() =>
        Assert.Equal((2, 40, 2600), Han(S("55m77p234s678s345p", "5m", riichi: true)));

    [Fact]
    public void シャンポン待ちのツモは暗刻() =>
        Assert.Equal((3, 30, 4000), Han(S("55m77p234s678s345p", "5m", tsumo: true, riichi: true)));

    [Fact]
    public void 七対子は25符() =>
        Assert.Equal((3, 25, 3200), Han(S("1122m3344p5566s7z", "7z", riichi: true)));

    [Fact]
    public void 二盃口は七対子より高く数える() =>
        Assert.Equal((3, 40, 5200), Han(S("112233m445566p7s", "7s")));

    [Fact]
    public void 立直ツモ平和は20符() =>
        Assert.Equal((3, 20, 2700), Han(S("23m456m789p234s55p", "1m", tsumo: true, riichi: true)));

    [Fact]
    public void 字牌の暗槓は32符() =>
        Assert.Equal((1, 70, 2300), Han(S("123m456p78s55z", "9s", melds: "a1111z")));

    [Fact]
    public void 鳴いた手の20符は30符にする() =>
        Assert.Equal((1, 30, 1000), Han(S("23m456p55s", "1m", melds: "p777z c789s")));

    [Fact]
    public void 純全帯么九() =>
        Assert.Equal((4, 40, 8000), Han(S("123m789m123p789s1s", "1s", riichi: true)));

    [Fact]
    public void 連風牌の雀頭は4符() =>
        Assert.Equal((1, 40, 2000), Han(S("123m456p789s23s11z", "4s", riichi: true, seat: TileKind.East)));

    [Fact]
    public void シャンポンのロンでは三暗刻にならない() =>
        Assert.Equal((1, 50, 1600), Han(S("111m222p33s44s567s", "3s", riichi: true)));

    [Fact]
    public void シャンポンのツモなら三暗刻() =>
        Assert.Equal((4, 40, 8000), Han(S("111m222p33s44s567s", "3s", tsumo: true, riichi: true)));

    private static (int, int, int) Han(ScoreResult r) => (r.Han, r.Fu, r.Payment);
}
