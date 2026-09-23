using System.Text;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// IAssetReaderが提供する操作Contractを定義するインターフェース。
/// </summary>
public interface IAssetReader
{
    /// <summary>
    /// 指定Assetが存在するか確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    bool Exists(string logicalPath);
    /// <summary>
    /// Binaryを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    byte[] ReadBinary(string logicalPath);
}

/// <summary>
/// IAssetReaderのBinary読込をUTF-8 Text読込へ変換する補助操作を提供する。
/// </summary>
public static class AssetReaderExtensions
{
    /// <summary>
    /// Textを読み取る。
    /// </summary>
    /// <param name="assets">Assetの読込元</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public static string ReadText(this IAssetReader assets, string logicalPath) =>
        Encoding.UTF8.GetString(assets.ReadBinary(logicalPath));
}
