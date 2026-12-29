using Mahjong.AI;

namespace Mahjong.Web.Game;

/// <summary>
/// CPU1〜CPU3 の強さ。管理者画面で選び、遊ぶ URL の ?cpu=… に 3 桁で入れる
/// (例: cpu=321 なら CPU1 が Lv3、CPU2 が Lv2、CPU3 が Lv1)。
/// </summary>
public static class CpuSettings
{
    /// <summary>CPU の人数。</summary>
    public const int Count = 3;

    /// <summary>選べる強さ(弱い順)。</summary>
    public static readonly AiLevel[] Levels = [AiLevel.Random, AiLevel.Efficiency, AiLevel.Defensive, AiLevel.Balanced, AiLevel.Strongest];

    /// <summary>URL で指定がないときの強さ。</summary>
    public static readonly IReadOnlyList<AiLevel> Default = [AiLevel.Efficiency, AiLevel.Efficiency, AiLevel.Efficiency];

    /// <summary>URL の cpu= の値から強さを決める。3 桁の 1〜5 でなければ既定値。</summary>
    public static IReadOnlyList<AiLevel> Parse(string? value)
    {
        if (value is not { Length: Count } || value.Any(c => c is < '1' or > '5')) return Default;
        return value.Select(c => (AiLevel)(c - '0')).ToArray();
    }

    /// <summary>URL の cpu= に書く値。</summary>
    public static string ToQuery(IReadOnlyList<AiLevel> levels) => string.Concat(levels.Select(l => (int)l));

    public static bool IsDefault(IReadOnlyList<AiLevel> levels) => levels.SequenceEqual(Default);

    /// <summary>画面に出す短い名前(例: "Lv3 押し引き")。</summary>
    public static string ShortName(AiLevel level) => level switch
    {
        AiLevel.Random => "Lv1 ランダム",
        AiLevel.Efficiency => "Lv2 牌効率",
        AiLevel.Defensive => "Lv3 押し引き",
        AiLevel.Balanced => "Lv4 攻守",
        AiLevel.Strongest => "Lv5 最強",
        _ => level.ToString(),
    };

    /// <summary>管理者画面の説明。</summary>
    public static string Description(AiLevel level) => level switch
    {
        AiLevel.Random => "弱い。和了できるとき以外はでたらめに打つ",
        AiLevel.Efficiency => "普通。和了に近づく牌を選んで打つ",
        AiLevel.Defensive => "やや強い。牌効率に加え、リーチされたら危ない牌を避けて守る",
        AiLevel.Balanced => "強い。Lv3 に加え、ドラ・赤ドラ・役牌を残して打点を落とさず、聴牌を保つときもなるべく安全な牌を切る",
        AiLevel.Strongest => "最強。Lv4 に加え、一向聴で 1 手先まで読んで良い形の聴牌を目指す。AI サポートとオートもこの強さ",
        _ => "",
    };
}
