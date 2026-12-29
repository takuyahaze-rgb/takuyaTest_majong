namespace Mahjong.Web.Game;

/// <summary>
/// 掛け声(バトルスタート・チー・ポン・カン・リーチ・ロン・ツモ・流局)の声の種類。
/// 管理者画面で選ぶと、発行する URL の設定の voice= に入る。
/// </summary>
/// <param name="Id">URL の voice= に書く値。</param>
/// <param name="Name">管理者画面に出す名前。</param>
/// <param name="Folder">音声のフォルダ(wwwroot からの相対パス)。ファイル名は演出の名前と同じ({名前}.wav)。</param>
/// <param name="Credit">画面に出すクレジット(音声ソフトの利用規約で表記が要るもの。要らなければ null)。</param>
public sealed record VoiceStyle(string Id, string Name, string Folder, string? Credit = null);

public static class VoiceSettings
{
    /// <summary>選べる声(管理者画面に並べる順)。</summary>
    public static readonly IReadOnlyList<VoiceStyle> All =
    [
        new("standard", "標準", "sounds"),
        // mahjong_effects/voice の音声(VOICEVOX のずんだもん)。利用規約により「VOICEVOX:ずんだもん」と表記する
        new("zundamon", "ずんだもん", "sounds/voices/zundamon", "VOICEVOX:ずんだもん"),
    ];

    /// <summary>URL で指定がないときの声。</summary>
    public static VoiceStyle Default => All[0];

    /// <summary>URL の voice= の値から声を決める(知らない値なら標準)。</summary>
    public static VoiceStyle Parse(string? value) =>
        All.FirstOrDefault(v => string.Equals(v.Id, value, StringComparison.OrdinalIgnoreCase)) ?? Default;

    public static bool IsDefault(VoiceStyle voice) => voice.Id == Default.Id;

    /// <summary>演出の掛け声のファイル。</summary>
    public static string SoundOf(VoiceStyle voice, string effectName) => $"{voice.Folder}/{effectName}.wav";
}
