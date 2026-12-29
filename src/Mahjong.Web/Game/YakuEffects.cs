namespace Mahjong.Web.Game;

/// <summary>役の演出の格。画像の色と、音声の効果音が変わる。</summary>
public enum YakuTier
{
    /// <summary>1〜2 翻の役とドラ(金とオレンジ)。</summary>
    Normal,

    /// <summary>3 翻以上の役(ピンクと紫)。</summary>
    High,

    /// <summary>役満(虹色)。</summary>
    Yakuman,

    /// <summary>満貫・跳満などの点数の区切り(赤と金)。</summary>
    Limit,
}

/// <summary>役 1 つの演出。</summary>
/// <param name="Name">点数計算の結果に出る役の名前(Mahjong.Core の IYaku.Name・ScoreTable の LimitName と同じ)。</param>
/// <param name="Id">画像・音声のファイル名。</param>
/// <param name="Reading">読み方(画像の下の小さな文字と、掛け声に使う)。</param>
/// <param name="Tier">演出の格。</param>
public sealed record YakuEffect(string Name, string Id, string Reading, YakuTier Tier)
{
    /// <summary>演出画像のパス(wwwroot からの相対パス)。</summary>
    public string Image => $"images/yaku/{Id}.png";

    /// <summary>掛け声のパス(wwwroot からの相対パス)。</summary>
    public string Voice => $"sounds/yaku/{Id}.wav";

    /// <summary>画像に大きく書く文字(「役牌 白」は「白」だけにする)。</summary>
    public string Label => Name.StartsWith("役牌 ") ? Name["役牌 ".Length..] : Name;
}

/// <summary>
/// すべての役と点数の区切りの演出の一覧。
/// このファイルは tools/EffectGen(画像)と tools/VoiceGen(掛け声)からも読み込む。System 以外の名前空間は使わないこと。
/// 役を足したら、両方のツールを実行し直す。
/// </summary>
public static class YakuEffects
{
    public static readonly IReadOnlyList<YakuEffect> All =
    [
        // 1 翻
        new("立直", "riichi", "リーチ", YakuTier.Normal),
        new("一発", "ippatsu", "イッパツ", YakuTier.Normal),
        new("門前清自摸和", "menzen_tsumo", "メンゼンツモ", YakuTier.Normal),
        new("平和", "pinfu", "ピンフ", YakuTier.Normal),
        new("断么九", "tanyao", "タンヤオ", YakuTier.Normal),
        new("一盃口", "iipeikou", "イーペーコー", YakuTier.Normal),
        new("役牌 白", "haku", "ハク", YakuTier.Normal),
        new("役牌 發", "hatsu", "ハツ", YakuTier.Normal),
        new("役牌 中", "chun", "チュン", YakuTier.Normal),
        new("自風牌", "jikaze", "ジカゼ", YakuTier.Normal),
        new("場風牌", "bakaze", "バカゼ", YakuTier.Normal),
        new("海底摸月", "haitei", "ハイテイ", YakuTier.Normal),
        new("河底撈魚", "houtei", "ホウテイ", YakuTier.Normal),
        new("嶺上開花", "rinshan", "リンシャンカイホウ", YakuTier.Normal),
        new("槍槓", "chankan", "チャンカン", YakuTier.Normal),
        // 2 翻
        new("両立直", "double_riichi", "ダブルリーチ", YakuTier.Normal),
        new("七対子", "chiitoitsu", "チートイツ", YakuTier.Normal),
        new("三色同順", "sanshoku", "サンショク", YakuTier.Normal),
        new("一気通貫", "ittsu", "イッツー", YakuTier.Normal),
        new("混全帯么九", "chanta", "チャンタ", YakuTier.Normal),
        new("対々和", "toitoi", "トイトイ", YakuTier.Normal),
        new("三暗刻", "sanankou", "サンアンコー", YakuTier.Normal),
        new("三色同刻", "sanshoku_doukou", "サンショクドーコー", YakuTier.Normal),
        new("三槓子", "sankantsu", "サンカンツ", YakuTier.Normal),
        new("小三元", "shousangen", "ショウサンゲン", YakuTier.Normal),
        new("混老頭", "honroutou", "ホンロートー", YakuTier.Normal),
        // 3 翻以上
        new("二盃口", "ryanpeikou", "リャンペーコー", YakuTier.High),
        new("混一色", "honitsu", "ホンイツ", YakuTier.High),
        new("純全帯么九", "junchan", "ジュンチャン", YakuTier.High),
        new("清一色", "chinitsu", "チンイツ", YakuTier.High),
        // 役満
        new("国士無双", "kokushi", "コクシムソウ", YakuTier.Yakuman),
        new("四暗刻", "suuankou", "スーアンコー", YakuTier.Yakuman),
        new("大三元", "daisangen", "ダイサンゲン", YakuTier.Yakuman),
        new("小四喜", "shousuushii", "ショウスーシー", YakuTier.Yakuman),
        new("大四喜", "daisuushii", "ダイスーシー", YakuTier.Yakuman),
        new("字一色", "tsuuiisou", "ツーイーソー", YakuTier.Yakuman),
        new("清老頭", "chinroutou", "チンロートー", YakuTier.Yakuman),
        new("緑一色", "ryuuiisou", "リューイーソー", YakuTier.Yakuman),
        new("九蓮宝燈", "chuuren", "チューレンポートー", YakuTier.Yakuman),
        new("四槓子", "suukantsu", "スーカンツ", YakuTier.Yakuman),
        new("天和", "tenhou", "テンホー", YakuTier.Yakuman),
        new("地和", "chiihou", "チーホー", YakuTier.Yakuman),
        // ドラ
        new("ドラ", "dora", "ドラ", YakuTier.Normal),
        new("赤ドラ", "akadora", "アカドラ", YakuTier.Normal),
        new("裏ドラ", "uradora", "ウラドラ", YakuTier.Normal),
        // 点数の区切り(流し満貫は流局時の役)
        new("満貫", "mangan", "マンガン", YakuTier.Limit),
        new("跳満", "haneman", "ハネマン", YakuTier.Limit),
        new("倍満", "baiman", "バイマン", YakuTier.Limit),
        new("三倍満", "sanbaiman", "サンバイマン", YakuTier.Limit),
        new("数え役満", "kazoe_yakuman", "カゾエヤクマン", YakuTier.Limit),
        new("役満", "yakuman", "ヤクマン", YakuTier.Limit),
        new("ダブル役満", "double_yakuman", "ダブルヤクマン", YakuTier.Limit),
        new("トリプル役満", "triple_yakuman", "トリプルヤクマン", YakuTier.Limit),
        new("流し満貫", "nagashi_mangan", "ナガシマンガン", YakuTier.Limit),
        // 3 人打ちの抜きドラ(画像の模様の乱数は並び順で決まるので、ほかの役の画像が変わらないよう最後に足す)
        new("抜きドラ", "nukidora", "ヌキドラ", YakuTier.Normal),
    ];

    /// <summary>役の名前から演出を探す(無ければ null。文字だけの演出にする)。</summary>
    public static YakuEffect? Find(string? name) => All.FirstOrDefault(e => e.Name == name);
}
