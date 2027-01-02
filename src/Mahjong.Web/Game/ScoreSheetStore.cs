using System.Text.Json;
using Mahjong.Online;

namespace Mahjong.Web.Game;

/// <summary>
/// この端末に保存した、対戦のスコアシート 1 つ分(部屋番号・保存した時刻・対局の記録)。
/// </summary>
/// <param name="Room">スコアシートの「部屋番号：」に出ていたもの(部屋主が入れ直したものを含む)。</param>
/// <param name="Code">対戦の部屋の番号(サーバーが付けたもの)。</param>
/// <param name="SavedUtc">最後に保存した時刻(UTC)。</param>
/// <param name="Entries">その部屋で終わった対局の記録(古い順。前回から手で入れた行も含む)。</param>
public sealed record SavedScoreSheet(string Room, string Code, DateTime SavedUtc, IReadOnlyList<ScoreBookEntry> Entries);

/// <summary>
/// 対戦のスコアシートを、この端末(ブラウザの localStorage)に部屋番号と一緒に保存しておく。
/// 別の日に同じ顔ぶれで続きを打つとき、待機画面の「スコアシートに前回の点を入力する」で部屋番号を入れると、保存したものを呼び出して表に入れられる。
/// サーバーは部屋が無くなると記録を消すので、端末に残す(前回その部屋にいた端末でしか呼び出せない)。
/// 部屋番号は使い回されることがあるので、同じ番号で別の日のものは別に残し、日時で選んでもらう。
/// </summary>
public sealed class ScoreSheetStore(IKeyValueStorage storage)
{
    public const string Key = "mahjong.scoresheets";

    /// <summary>残しておく数(新しいものから)。</summary>
    public const int MaxSheets = 20;

    /// <summary>保存したスコアシート(新しい順)。</summary>
    public async Task<IReadOnlyList<SavedScoreSheet>> LoadAsync()
    {
        string? json = await storage.GetAsync(Key);
        if (string.IsNullOrEmpty(json)) return [];
        try
        {
            var list = JsonSerializer.Deserialize<List<SavedScoreSheet>>(json);
            return list?.Where(s => s is { Entries.Count: > 0 } && s.Room is not null && s.Code is not null).ToList() ?? [];
        }
        catch (JsonException) { return []; }   // 壊れていたら無かったことにする
    }

    /// <summary>
    /// 終局したときのスコアシートを保存する。同じ部屋の同じ続き(前に保存したものの行が、頭からそのまま入っている)なら、前のものと入れ替える。
    /// </summary>
    public async Task SaveAsync(string room, string code, IReadOnlyList<ScoreBookEntry> entries, DateTime nowUtc)
    {
        if (entries.Count == 0) return;
        var list = Merge(await LoadAsync(), new SavedScoreSheet(room, code, nowUtc, entries.ToList()));
        await storage.SetAsync(Key, JsonSerializer.Serialize(list));
    }

    /// <summary>部屋番号(「部屋番号：」に出ていたもの・部屋の番号のどちらか)が合う、保存したスコアシート(新しい順)。</summary>
    public static IReadOnlyList<SavedScoreSheet> Find(IReadOnlyList<SavedScoreSheet> sheets, string room)
    {
        string key = Normalize(room);
        if (key.Length == 0) return [];
        return sheets.Where(s => Normalize(s.Room) == key || Normalize(s.Code) == key).ToList();
    }

    /// <summary>部屋番号を比べられる形にする(前後の空白を取り、全角の英数字を半角に、英字を大文字にする)。</summary>
    public static string Normalize(string? text) =>
        new string((text ?? "").Trim().Select(c => c switch
        {
            >= '０' and <= '９' => (char)('0' + (c - '０')),
            >= 'Ａ' and <= 'Ｚ' => (char)('A' + (c - 'Ａ')),
            >= 'ａ' and <= 'ｚ' => (char)('A' + (c - 'ａ')),
            _ => char.ToUpperInvariant(c),
        }).ToArray());

    /// <summary>新しいものを先頭に足す(同じ続きの前のものは消す)。多すぎたら古いものから捨てる。</summary>
    internal static List<SavedScoreSheet> Merge(IReadOnlyList<SavedScoreSheet> sheets, SavedScoreSheet sheet)
    {
        var list = sheets.Where(s => !SameSeries(s, sheet)).ToList();
        list.Insert(0, sheet);
        return list.Take(MaxSheets).ToList();
    }

    /// <summary>同じ部屋の同じ続きか(前のものの行が、新しいものの頭にそのまま入っている)。</summary>
    internal static bool SameSeries(SavedScoreSheet old, SavedScoreSheet now) =>
        old.Code == now.Code && old.Entries.Count <= now.Entries.Count
        && old.Entries.Select(Fingerprint).SequenceEqual(now.Entries.Take(old.Entries.Count).Select(Fingerprint));

    private static string Fingerprint(ScoreBookEntry e) =>
        string.Join(",", e.Names) + "|" + string.Join(",", e.FinalScores) + "|" + e.StartedUtc?.Ticks + "|" + e.EndedUtc?.Ticks;
}
