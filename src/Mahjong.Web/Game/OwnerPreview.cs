namespace Mahjong.Web.Game;

/// <summary>
/// 管理者の設定(実行する前のもの)が、自分の画面と参加者の画面にそれぞれ何を出すかを求める。
/// 詳細設定で、選んだものを実行する前に「自分の画面」「参加者の画面」として見せるために使う。
/// 参加者の分は、参加者が同じ URL の設定で入っているものとして求める(初期設定のときは、それぞれの URL の設定のまま)。
/// </summary>
public static class OwnerPreview
{
    /// <summary>吹き出しのスタンプを使えるか(自分・参加者)。</summary>
    public static (bool Mine, bool Others) TextStamps(OwnerStyle style, bool byUrl) => style.TextStampScope switch
    {
        OwnerScope.Everyone => (true, true),
        OwnerScope.OnlyMe => (true, false),
        _ => (byUrl, byUrl),
    };

    /// <summary>使えるキャラクタースタンプの ID(自分・参加者。並びは Stamps.All の順)。</summary>
    public static (IReadOnlyList<string> Mine, IReadOnlyList<string> Others) CharacterStamps(OwnerStyle style, IEnumerable<string> byUrl)
    {
        var usual = Stamps.KnownCharacterIds(byUrl);
        var chosen = style.Stamps is { } s ? Stamps.KnownCharacterIds(s) : usual;
        return style.StampScope switch
        {
            OwnerScope.Everyone => (chosen, chosen),
            OwnerScope.OnlyMe => (chosen, []),
            _ => (usual, usual),
        };
    }

    /// <summary>選べるアイコンの ID(自分・参加者。並びは OwnerIcons.All の順)。「自分のみ」でも、管理者が選んだアイコンは参加者の画面に出る。</summary>
    public static (IReadOnlyList<string> Mine, IReadOnlyList<string> Others) Icons(OwnerStyle style, IEnumerable<string> byUrl)
    {
        var usual = OwnerIcons.KnownIds(byUrl);
        var chosen = style.Icons is { } i ? OwnerIcons.KnownIds(i) : usual;
        return style.IconScope switch
        {
            OwnerScope.Everyone => (chosen, chosen),
            OwnerScope.OnlyMe => (chosen, []),
            _ => (usual, usual),
        };
    }

    /// <summary>
    /// 管理者のポン・ロンなどの掛け声が、自分の画面と参加者の画面でどの声になるか。
    /// 参加者が null のときは、参加者それぞれの URL の設定の声のまま(管理者は変えない)。
    /// </summary>
    public static (VoiceStyle Mine, VoiceStyle? Others) Voice(OwnerStyle style, VoiceStyle usual) =>
        VoiceOf(style.VoiceScope, style.Voice, usual);

    /// <summary>管理者が和了したときの役の読み上げの声(参加者が null のときは、それぞれの URL の設定の声のまま)。</summary>
    public static (VoiceStyle Mine, VoiceStyle? Others) YakuVoice(OwnerStyle style, VoiceStyle usual) =>
        VoiceOf(style.YakuVoiceScope, style.YakuVoice, usual);

    private static (VoiceStyle Mine, VoiceStyle? Others) VoiceOf(OwnerScope scope, string? id, VoiceStyle usual)
    {
        var chosen = VoiceSettings.All.FirstOrDefault(v => v.Id == id) ?? usual;
        return scope switch
        {
            OwnerScope.Everyone => (chosen, chosen),
            OwnerScope.OnlyMe => (chosen, null),
            _ => (usual, null),
        };
    }

    /// <summary>オートのボタンを出すかと、その強さ(自分も参加者も同じ)。</summary>
    public static (bool Shown, Mahjong.AI.AiLevel Level) Auto(OwnerStyle style, Mahjong.AI.AiLevel usual) => style.Auto switch
    {
        OwnerAuto.Show => (true, style.AutoLevel ?? usual),
        OwnerAuto.Hide => (false, usual),
        _ => (true, usual),
    };

    /// <summary>実行していない変更があるか(保存する形で比べる。スタンプ・アイコンの並びが同じなら同じ)。</summary>
    public static bool HasChanges(OwnerStyle? draft, OwnerStyle current) => draft is not null && draft.Format() != current.Format();
}
