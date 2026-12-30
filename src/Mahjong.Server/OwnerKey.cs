using System.Security.Cryptography;
using System.Text;

namespace Mahjong.Server;

/// <summary>
/// 管理者の合言葉(Render の環境変数 MAHJONG_OWNER_KEY に置く。手元では設定 OwnerKey)。
/// 合言葉はこのサーバーと管理者の端末にだけあり、リポジトリには書かない。置いていなければ、誰も管理者にならない。
/// </summary>
public sealed class OwnerKey(string? value)
{
    /// <summary>環境変数の名前。</summary>
    public const string EnvironmentName = "MAHJONG_OWNER_KEY";

    private readonly byte[]? _hash = Canonical(value, trimQuotes: true) is { } v ? Hash(v) : null;

    /// <summary>合言葉が置かれているか(起動のログに出す。合言葉そのものは出さない)。</summary>
    public bool IsConfigured => _hash is not null;

    /// <summary>合言葉が合っているか(かかる時間で中身を推し量られないよう、ハッシュを決まった時間で比べる)。</summary>
    public bool Matches(string? key) =>
        _hash is not null && key is { Length: <= 256 } && Canonical(key, trimQuotes: false) is { } k
        && CryptographicOperations.FixedTimeEquals(_hash, Hash(k));

    /// <summary>
    /// 比べる形にそろえる。全角と半角(iPhone の日本語キーボードで「Ａ」「１」が入るなど)を同じ文字にし、前後の空白を外す。
    /// 環境変数のほうは、値を囲む引用符(" や ')も外す。
    /// </summary>
    private static string? Canonical(string? s, bool trimQuotes)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var t = s.Normalize(NormalizationForm.FormKC).Trim();
        if (trimQuotes && t.Length >= 2 && (t[0] == '"' || t[0] == '\'') && t[^1] == t[0]) t = t[1..^1].Trim();
        return t.Length == 0 ? null : t;
    }

    private static byte[] Hash(string s) => SHA256.HashData(Encoding.UTF8.GetBytes(s));
}
