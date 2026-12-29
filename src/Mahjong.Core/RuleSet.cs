namespace Mahjong.Core;

/// <summary>対局の長さ。</summary>
public enum GameLength { Tonpuu, Hanchan }

/// <summary>複数人が同時にロンしたときの扱い。</summary>
public enum MultipleRonRule
{
    /// <summary>ダブロンまで認める(三家和は流局)。</summary>
    DoubleRon,
    /// <summary>頭ハネ(放銃者から見て下家に近い 1 人だけが和了)。</summary>
    HeadBump,
}

/// <summary>ルール設定。既定値は設計書 2 章の表に従う。</summary>
public sealed record RuleSet
{
    public static RuleSet Default { get; } = new();

    /// <summary>雀魂準拠の 3 人打ち(持ち点 35000・返し 40000・赤は 5p と 5s)。</summary>
    public static RuleSet Sanma { get; } = new() { PlayerCount = 3, StartingPoints = 35000, ReturnPoints = 40000 };

    /// <summary>人数(4 または 3)。3 人打ちは萬子の 2〜8 を抜き、チーなし・北抜きドラあり。</summary>
    public int PlayerCount { get; init; } = 4;

    /// <summary>3 人打ちか。</summary>
    public bool IsSanma => PlayerCount == 3;

    /// <summary>この人数のルールにした写し(3 人打ちなら持ち点・返し点も 3 人打ちの値にする)。</summary>
    public RuleSet WithPlayerCount(int playerCount) => playerCount == 3
        ? this with { PlayerCount = 3, StartingPoints = Sanma.StartingPoints, ReturnPoints = Sanma.ReturnPoints }
        : this with { PlayerCount = 4, StartingPoints = Default.StartingPoints, ReturnPoints = Default.ReturnPoints };

    /// <summary>1 本場あたりのロンの加算(4 人打ちは 300 点、3 人打ちは 200 点)。</summary>
    public int HonbaRonPoints => 100 * (PlayerCount - 1);

    /// <summary>流局時の不聴罰符の合計(4 人打ちは 3000 点、3 人打ちは 2000 点)。</summary>
    public int NotenPenalty => 1000 * (PlayerCount - 1);

    public GameLength Length { get; init; } = GameLength.Hanchan;

    /// <summary>持ち点。</summary>
    public int StartingPoints { get; init; } = 25000;

    /// <summary>返し点。</summary>
    public int ReturnPoints { get; init; } = 30000;

    /// <summary>赤ドラの枚数(0 または 3。3 なら萬子・筒子・索子の 5 が各 1 枚。3 人打ちは 5m がないので 5p・5s の 2 枚)。</summary>
    public int RedFiveCount { get; init; } = 3;

    /// <summary>喰いタン(副露した断么九)を認めるか。</summary>
    public bool Kuitan { get; init; } = true;

    /// <summary>後付けを認めるか(判定はエンジン側で行う)。</summary>
    public bool Atozuke { get; init; } = true;

    /// <summary>西入・サドンデスを行うか。</summary>
    public bool WestRound { get; init; } = false;

    /// <summary>流し満貫を認めるか。</summary>
    public bool NagashiMangan { get; init; } = true;

    public MultipleRonRule MultipleRon { get; init; } = MultipleRonRule.DoubleRon;
}
