namespace Seisei3DActionGame.Assets;

/// <summary>
/// GameAssets.pack内のAsset Pathを小文字・スラッシュ形式へ正規化し、不正Pathを拒否する。
/// </summary>
public static class AssetPath {

    /// <summary>
    /// 対象を正規化する。
    /// </summary>
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>変換後の値を返す。</returns>
    public static string Normalize(string logicalPath) {

        string normalized = logicalPath.Replace('\\', '/').ToLowerInvariant();
        while (normalized.StartsWith("./", StringComparison.Ordinal)) {

            normalized = normalized[2..];

        }

        if (string.IsNullOrWhiteSpace(normalized) || normalized.StartsWith('/') || normalized.Contains("../", StringComparison.Ordinal)) {

            throw new ArgumentException("アセットの論理パスが不正です。", nameof(logicalPath));

        }

        return normalized;

    }

}
