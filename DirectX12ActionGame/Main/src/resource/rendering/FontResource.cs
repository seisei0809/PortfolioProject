using System.Text.Json;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Font設定と共有Native Font Handleを所有し、複数Textから再利用できるようにする。
/// </summary>
public sealed class FontResource : IDisposable
{
    /// <summary>
    /// Asset Pathを取得する。
    /// </summary>
    public string AssetPath { get; }
    /// <summary>
    /// Font Asset Pathを取得する。
    /// </summary>
    public string FontAssetPath { get; }
    /// <summary>
    /// Registered Charactersを取得する。
    /// </summary>
    public string RegisteredCharacters { get; }
    /// <summary>
    /// Source Pixel Heightを取得する。
    /// </summary>
    public float SourcePixelHeight { get; }
    /// <summary>
    /// Atlas Widthを取得する。
    /// </summary>
    public uint AtlasWidth { get; }
    /// <summary>
    /// Atlas Heightを取得する。
    /// </summary>
    public uint AtlasHeight { get; }
    /// <summary>
    /// Glyph Paddingを取得する。
    /// </summary>
    public uint GlyphPadding { get; }

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeFont?.Dispose();
        _nativeFont = null;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 対象を事前準備する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    internal void Prepare(CoreRuntime core)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        ArgumentNullException.ThrowIfNull(core);
        core.PrepareFontAsset(
            FontAssetPath,
            RegisteredCharacters,
            SourcePixelHeight,
            AtlasWidth,
            AtlasHeight,
            GlyphPadding);
    }
    /// <summary>
    /// 対象をNative Resourceへ接続する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    internal NativeFont Bind(CoreRuntime core)
    {
        ArgumentNullException.ThrowIfNull(core);
        _nativeFont ??= core.CreateFont(
            FontAssetPath,
            RegisteredCharacters,
            SourcePixelHeight,
            AtlasWidth,
            AtlasHeight,
            GlyphPadding);
        return _nativeFont;
    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name="assets">Assetの読込元</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal static FontResource Load(IAssetReader assets, string logicalPath)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        ArgumentNullException.ThrowIfNull(assets);
        /// <summary>
        /// normalizedPathを保持する。
        /// </summary>
        string normalizedPath = Assets.AssetPath.Normalize(logicalPath);
        /// <summary>
        /// documentを保持する。
        /// </summary>
        using JsonDocument document = JsonDocument.Parse(assets.ReadText(normalizedPath));
        /// <summary>
        /// rootを保持する。
        /// </summary>
        JsonElement root = document.RootElement;

        /// <summary>
        /// fontAssetPathを保持する。
        /// </summary>
        string fontAssetPath = Assets.AssetPath.Normalize(
            root.GetProperty("font").GetString()
            ?? throw new InvalidDataException("Font Resource needs a font path."));
        /// <summary>
        /// registeredCharactersを保持する。
        /// </summary>
        string registeredCharacters = root.GetProperty("registeredCharacters").GetString()
            ?? throw new InvalidDataException("Font Resource needs registeredCharacters.");
        /// <summary>
        /// sourcePixelHeightを保持する。
        /// </summary>
        float sourcePixelHeight = root.TryGetProperty("sourcePixelHeight", out JsonElement sourceHeight)
            ? sourceHeight.GetSingle()
            : 48.0f;
        /// <summary>
        /// atlasWidthを保持する。
        /// </summary>
        uint atlasWidth = root.TryGetProperty("atlasWidth", out JsonElement width)
            ? width.GetUInt32()
            : 2048;
        /// <summary>
        /// atlasHeightを保持する。
        /// </summary>
        uint atlasHeight = root.TryGetProperty("atlasHeight", out JsonElement height)
            ? height.GetUInt32()
            : 2048;
        /// <summary>
        /// glyphPaddingを保持する。
        /// </summary>
        uint glyphPadding = root.TryGetProperty("glyphPadding", out JsonElement padding)
            ? padding.GetUInt32()
            : 8;

        if (!assets.Exists(fontAssetPath) ||
            string.IsNullOrEmpty(registeredCharacters) ||
            !float.IsFinite(sourcePixelHeight) || sourcePixelHeight <= 0.0f ||
            atlasWidth is < 64 or > 4096 ||
            atlasHeight is < 64 or > 4096 ||
            glyphPadding is 0 or > 64)
        {
            throw new InvalidDataException($"Font Resource settings are invalid: {normalizedPath}");
        }

        return new FontResource(
            normalizedPath,
            fontAssetPath,
            registeredCharacters,
            sourcePixelHeight,
            atlasWidth,
            atlasHeight,
            glyphPadding);
    }

    /// <summary>
    /// Native Fontを保持する。
    /// </summary>
    private NativeFont? _nativeFont;

    /// <summary>
    /// FontResourceを初期化する。
    /// </summary>
    /// <param name="assetPath">AssetPack内のLogical Asset Path</param>
    /// <param name="fontAssetPath">fontAssetのLogical PathまたはFile Path</param>
    /// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
    /// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
    /// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
    /// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
    /// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
    private FontResource(
        string assetPath,
        string fontAssetPath,
        string registeredCharacters,
        float sourcePixelHeight,
        uint atlasWidth,
        uint atlasHeight,
        uint glyphPadding)
    {
        AssetPath = assetPath;
        FontAssetPath = fontAssetPath;
        RegisteredCharacters = registeredCharacters;
        SourcePixelHeight = sourcePixelHeight;
        AtlasWidth = atlasWidth;
        AtlasHeight = atlasHeight;
        GlyphPadding = glyphPadding;
    }
}
