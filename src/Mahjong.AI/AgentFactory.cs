using Mahjong.Core;

namespace Mahjong.AI;

/// <summary>AI の強さ。</summary>
public enum AiLevel
{
    /// <summary>Lv1: ランダム。</summary>
    Random = 1,
    /// <summary>Lv2: 牌効率。</summary>
    Efficiency = 2,
    /// <summary>Lv3: 押し引き(リーチ者がいれば危険牌を避け、手が遅ければオリる)。</summary>
    Defensive = 3,

    /// <summary>Lv4: 攻守バランス(ドラ・役牌を残して打点を落とさない・聴牌を保ちつつ安全な牌を切る・壁や鳴いている相手も見て守る)。</summary>
    Balanced = 4,

    /// <summary>Lv5: 最強(Lv4 に加え、一向聴で 1 手先まで読んで良い形の聴牌を目指し、局の終わりは聴牌料を取りにいく)。AI サポートとオートもこれを使う。</summary>
    Strongest = 5,
}

/// <summary>強さを指定して AI を作る。</summary>
public sealed class AgentFactory
{
    public IPlayerAgent Create(AiLevel level, int seed = 0) => level switch
    {
        AiLevel.Random => new RandomAgent(seed),
        AiLevel.Efficiency => new EfficiencyAgent(),
        AiLevel.Defensive => new DefensiveAgent(),
        AiLevel.Balanced => new StrongAgent(StrongAgent.Balanced),
        AiLevel.Strongest => new StrongAgent(StrongAgent.Strongest),
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "未対応の AI レベルです。"),
    };

    public static string DisplayName(AiLevel level) => level switch
    {
        AiLevel.Random => "Lv1(ランダム)",
        AiLevel.Efficiency => "Lv2(牌効率)",
        AiLevel.Defensive => "Lv3(押し引き)",
        AiLevel.Balanced => "Lv4(攻守バランス)",
        AiLevel.Strongest => "Lv5(最強)",
        _ => level.ToString(),
    };
}
