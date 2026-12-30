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

    private readonly byte[]? _hash = string.IsNullOrWhiteSpace(value) ? null : SHA256.HashData(Encoding.UTF8.GetBytes(value.Trim()));

    /// <summary>合言葉が合っているか(かかる時間で中身を推し量られないよう、ハッシュを決まった時間で比べる)。</summary>
    public bool Matches(string? key) =>
        _hash is not null && !string.IsNullOrWhiteSpace(key) && key.Length <= 256
        && CryptographicOperations.FixedTimeEquals(_hash, SHA256.HashData(Encoding.UTF8.GetBytes(key.Trim())));
}
