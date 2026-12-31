namespace Mahjong.Web.Game;

/// <summary>
/// クレジットで合言葉が合ったあと「管理者画面へ」で飛んだとき、飛ぶ前の URL(遊んでいた画面)を覚えておく。
/// 管理者画面・URL管理画面で「この URL から来た」と分かるようにし、その URL を無効にしやすくする。
/// 端末の localStorage に「時刻(UTC)」「URL」を改行でつないで保存する。
/// </summary>
public sealed record AdminReferrer(DateTime At, string Url)
{
    /// <summary>端末に保存するときの名前。</summary>
    public const string StorageKey = "mahjong.admin.from";

    /// <summary>飛ぶ前の URL が、発行した URL(?t=ID)ならその ID。発行した URL でなければ null。</summary>
    public string? LinkId => LinkIdOf(Url);

    /// <summary>保存する形。</summary>
    public string Format() => $"{At.ToUniversalTime():o}\n{Url}";

    /// <summary>保存した形から読む(壊れていたら null)。</summary>
    public static AdminReferrer? Parse(string? text)
    {
        var parts = (text ?? "").Split('\n', 2);
        if (parts.Length != 2 || parts[1].Length == 0) return null;
        if (!DateTime.TryParse(parts[0], null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)) return null;
        return new AdminReferrer(at.ToUniversalTime(), parts[1]);
    }

    /// <summary>URL の ?t= の値(発行した URL の ID)。無ければ null。</summary>
    public static string? LinkIdOf(string? url)
    {
        if (url is null) return null;
        int q = url.IndexOf('?');
        if (q < 0) return null;
        string query = url[(q + 1)..];
        int hash = query.IndexOf('#');
        if (hash >= 0) query = query[..hash];
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = pair.Split('=', 2);
            if (kv[0] == "t" && kv.Length == 2 && kv[1].Length > 0) return Uri.UnescapeDataString(kv[1]);
        }
        return null;
    }
}
