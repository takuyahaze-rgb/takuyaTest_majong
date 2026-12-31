namespace Mahjong.Web.Game;

/// <summary>
/// 管理者の設定(実行する前のもの)の片側が、その画面(自分の画面・参加者の画面)に実際に何を出すかを求める。
/// 初期設定(null)は URL の設定に置き換える。参加者の分は、参加者が同じ URL の設定で入っているものとして求める。
/// 詳細設定で、選んだものを実行する前に見せるために使う。
/// </summary>
public static class OwnerPreview
{
    /// <summary>吹き出しのスタンプを使えるか。</summary>
    public static bool TextStamps(OwnerSide side, bool byUrl) => side.TextStamps ?? byUrl;

    /// <summary>使えるキャラクタースタンプの ID(並びは Stamps.All の順)。</summary>
    public static IReadOnlyList<string> CharacterStamps(OwnerSide side, IEnumerable<string> byUrl) =>
        Stamps.KnownCharacterIds(side.Stamps ?? byUrl);

    /// <summary>選べるアイコンの ID(並びは OwnerIcons.All の順)。</summary>
    public static IReadOnlyList<string> Icons(OwnerSide side, IEnumerable<string> byUrl) =>
        OwnerIcons.KnownIds(side.Icons ?? byUrl);

    /// <summary>
    /// 管理者のポン・ロンなどの掛け声が、その画面でどの声になるか。自分の画面は決めていなければ <paramref name="usual"/>(URL の設定の声)。
    /// 参加者の画面(<paramref name="others"/>)は、決めていなければ null(参加者それぞれの URL の設定の声のまま)。
    /// </summary>
    public static VoiceStyle? Voice(OwnerSide side, VoiceStyle usual, bool others) => Find(side.Voice) ?? (others ? null : usual);

    /// <summary>管理者が和了したときの役の読み上げの声(<see cref="Voice"/> と同じ決め方)。</summary>
    public static VoiceStyle? YakuVoice(OwnerSide side, VoiceStyle usual, bool others) => Find(side.YakuVoice) ?? (others ? null : usual);

    private static VoiceStyle? Find(string? id) => id is null ? null : VoiceSettings.All.FirstOrDefault(v => v.Id == id);

    /// <summary>その画面でオートのボタンを出すかと、その強さ(初期設定はボタンを出し、強さは <paramref name="usual"/> = URL の設定)。</summary>
    public static (bool Shown, Mahjong.AI.AiLevel Level) Auto(OwnerSide side, Mahjong.AI.AiLevel usual) => side.Auto switch
    {
        OwnerAuto.Show => (true, side.AutoLevel ?? usual),
        OwnerAuto.Hide => (false, usual),
        _ => (true, usual),
    };

    /// <summary>実行していない変更があるか(保存する形で比べる。スタンプ・アイコンの並びが同じなら同じ)。</summary>
    public static bool HasChanges(OwnerStyle? draft, OwnerStyle current) => draft is not null && draft.Format() != current.Format();
}
