namespace Mahjong.Web.Game;

/// <summary>クレジットの 1 行(表記と、使っているところ)。</summary>
public sealed record CreditEntry(string Credit, string Usage);

/// <summary>
/// 画面に出すクレジット。いま遊んでいるモードで実際に使う声のものだけを出す
/// (例: 掛け声がずんだもんなら「VOICEVOX:ずんだもん」。月城玲奈の声の「VOICEVOX:四国めたん」はヒロインモードのときだけ)。
/// 表記が要らない声(標準の声)だけなら空。
/// </summary>
public static class Credits
{
    public static IReadOnlyList<CreditEntry> For(GameMode mode, VoiceStyle voice, VoiceStyle yakuVoice,
        IReadOnlyDictionary<string, HeroineVoice>? heroineVoices)
    {
        var uses = new List<CreditEntry>();
        if (voice.Credit is { } v) uses.Add(new(v, "掛け声"));
        if (yakuVoice.Credit is { } y) uses.Add(new(y, "役の読み上げ"));
        // 女の子の声はヒロインモードのときだけ(紹介の順)
        if (mode == GameMode.Heroine && heroineVoices is not null)
            foreach (var h in HeroineCatalog.All)
                if (heroineVoices.TryGetValue(h.Id, out var hv)) uses.Add(new(hv.Credit, $"{h.Name}の声"));
        // 同じ表記はまとめる
        return uses.GroupBy(u => u.Credit)
            .Select(g => new CreditEntry(g.Key, string.Join("・", g.Select(u => u.Usage).Distinct())))
            .ToArray();
    }
}
