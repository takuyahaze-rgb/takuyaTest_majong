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
    /// <param name="heroines">遊べる女の子(管理者が URL の設定 heroines= で解放した子。null なら全員)。解放していない子の声は載せない。</param>
    public static IReadOnlyList<CreditEntry> For(GameMode mode, VoiceStyle voice, VoiceStyle yakuVoice,
        IReadOnlyDictionary<string, HeroineVoice>? heroineVoices, IReadOnlyCollection<Heroine>? heroines = null)
    {
        var uses = new List<CreditEntry>();
        if (voice.Credit is { } v) uses.Add(new(v, "掛け声"));
        if (yakuVoice.Credit is { } y) uses.Add(new(y, "役の読み上げ"));
        // 女の子の声はヒロインモードのときだけ(紹介の順)
        if (mode == GameMode.Heroine && heroineVoices is not null)
            foreach (var h in heroines ?? HeroineCatalog.All)
                if (heroineVoices.TryGetValue(h.Id, out var hv) && hv.Credit is { } hc) uses.Add(new(hc, $"{h.Name}の声"));
        // 同じ表記はまとめる
        return uses.GroupBy(u => u.Credit)
            .Select(g => new CreditEntry(g.Key, string.Join("・", g.Select(u => u.Usage).Distinct())))
            .ToArray();
    }
}
