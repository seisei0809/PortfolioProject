using Seisei3DActionGame.Data;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Font設定と共有Native Font Handleを所有し、複数Textから再利用できるようにする。
/// </summary>
public sealed class FontResource : IDisposable {

    /// <summary>
    /// Native Fontを保持する。
    /// </summary>
    private NativeFont? _nativeFont;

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
    /// 検証済みBuilderの値を、このFontResourceへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private FontResource(Builder builder) {

        string assetPath = builder.AssetPath;
        string fontAssetPath = builder.FontAssetPath;
        string registeredCharacters = builder.RegisteredCharacters;
        float sourcePixelHeight = builder.SourcePixelHeight;
        uint atlasWidth = builder.AtlasWidth;
        uint atlasHeight = builder.AtlasHeight;
        uint glyphPadding = builder.GlyphPadding;
        AssetPath = assetPath;
        FontAssetPath = fontAssetPath;
        RegisteredCharacters = registeredCharacters;
        SourcePixelHeight = sourcePixelHeight;
        AtlasWidth = atlasWidth;
        AtlasHeight = atlasHeight;
        GlyphPadding = glyphPadding;

    }

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeFont?.Dispose();
        _nativeFont = null;
        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// 対象を事前準備する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    internal void Prepare(CoreRuntime core) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        ArgumentNullException.ThrowIfNull(core);
        core.PrepareFontAsset(fontAssetPath: FontAssetPath, registeredCharacters: RegisteredCharacters, sourcePixelHeight: SourcePixelHeight, atlasWidth: AtlasWidth, atlasHeight: AtlasHeight, glyphPadding: GlyphPadding);

    }
    /// <summary>
    /// 対象をNative Resourceへ接続する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    internal NativeFont Bind(CoreRuntime core) {

        ArgumentNullException.ThrowIfNull(core);
        _nativeFont ??= core.CreateFont(fontAssetPath: FontAssetPath, registeredCharacters: RegisteredCharacters, sourcePixelHeight: SourcePixelHeight, atlasWidth: AtlasWidth, atlasHeight: AtlasHeight, glyphPadding: GlyphPadding);
        return _nativeFont;

    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name = "assets">Assetの読込元</param>
    /// <param name = "logicalPath">対象AssetのPath</param>
    internal static FontResource Load(CoreAssetReader assets, string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        ArgumentNullException.ThrowIfNull(assets);
        string normalizedPath = Assets.AssetPath.Normalize(logicalPath);
        DataNode root = DataSerializer.LoadNode(assets, normalizedPath);
        string fontAssetPath = Assets.AssetPath.Normalize(root.Get("font").AsString());
        string registeredCharacters = root.Get("registeredCharacters").AsString();
        float sourcePixelHeight = root.TryGet("sourcePixelHeight", out DataNode sourceHeight) ? sourceHeight.AsFloat() : 48.0f;
        uint atlasWidth = root.TryGet("atlasWidth", out DataNode width) ? width.AsUInt() : 2048;
        uint atlasHeight = root.TryGet("atlasHeight", out DataNode height) ? height.AsUInt() : 2048;
        uint glyphPadding = root.TryGet("glyphPadding", out DataNode padding) ? padding.AsUInt() : 8;
        SettingsValidation.Require(assets.Exists(fontAssetPath), normalizedPath, "font asset must exist");
        SettingsValidation.Require(!string.IsNullOrEmpty(registeredCharacters), normalizedPath, "registered characters required");
        SettingsValidation.Number(sourcePixelHeight, $"{normalizedPath}.sourcePixelHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(atlasWidth is >= 64 and <= 4096, $"{normalizedPath}.atlasWidth", "must be between 64 and 4096");
        SettingsValidation.Require(atlasHeight is >= 64 and <= 4096, $"{normalizedPath}.atlasHeight", "must be between 64 and 4096");
        SettingsValidation.Require(glyphPadding is not (0 or > 64), $"{normalizedPath}.glyphPadding", "must not be 0 and must be at most 64");

        return new FontResource.Builder().WithAssetPath(normalizedPath).WithFontAssetPath(fontAssetPath).WithRegisteredCharacters(registeredCharacters).WithSourcePixelHeight(sourcePixelHeight).WithAtlasWidth(atlasWidth).WithAtlasHeight(atlasHeight).WithGlyphPadding(glyphPadding).Build();

    }

    /// <summary>
    /// FontResourceの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// ModelまたはFontのPack内Pathを保持する。
        /// </summary>
        private string? _assetPath;
        /// <summary>
        /// Pack内のFont FileのPathを保持する。
        /// </summary>
        private string? _fontAssetPath;
        /// <summary>
        /// Font Atlasへ登録する文字の一覧を保持する。
        /// </summary>
        private string? _registeredCharacters;
        /// <summary>
        /// SourcePixelHeightを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasSourcePixelHeight;
        /// <summary>
        /// AtlasWidthを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasAtlasWidth;
        /// <summary>
        /// AtlasHeightを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasAtlasHeight;
        /// <summary>
        /// GlyphPaddingを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasGlyphPadding;

        /// <summary>
        /// ModelまたはFontのPack内Pathを保持する。
        /// </summary>
        internal string AssetPath => BuilderValidation.Required(_assetPath, nameof(AssetPath));
        /// <summary>
        /// Pack内のFont FileのPathを保持する。
        /// </summary>
        internal string FontAssetPath => BuilderValidation.Required(_fontAssetPath, nameof(FontAssetPath));
        /// <summary>
        /// Font Atlasへ登録する文字の一覧を保持する。
        /// </summary>
        internal string RegisteredCharacters => BuilderValidation.Required(_registeredCharacters, nameof(RegisteredCharacters));
        /// <summary>
        /// Fontを焼き込む基準のPixel高さを保持する。
        /// </summary>
        internal float SourcePixelHeight { get; private set; }
        /// <summary>
        /// 文字Atlasの横Pixel数を保持する。
        /// </summary>
        internal uint AtlasWidth { get; private set; }
        /// <summary>
        /// 文字Atlasの縦Pixel数を保持する。
        /// </summary>
        internal uint AtlasHeight { get; private set; }
        /// <summary>
        /// Glyphの間に置くPixel余白を保持する。
        /// </summary>
        internal uint GlyphPadding { get; private set; }

        /// <summary>
        /// ModelまたはFontのPack内Pathを指定する。
        /// </summary>
        /// <param name = "value">ModelまたはFontのPack内Path</param>
        /// <returns>このBuilder</returns>
        public Builder WithAssetPath(string value) {

            _assetPath = value;
            return this;

        }
        /// <summary>
        /// Pack内のFont FileのPathを指定する。
        /// </summary>
        /// <param name = "value">Pack内のFont FileのPath</param>
        /// <returns>このBuilder</returns>
        public Builder WithFontAssetPath(string value) {

            _fontAssetPath = value;
            return this;

        }
        /// <summary>
        /// Font Atlasへ登録する文字の一覧を指定する。
        /// </summary>
        /// <param name = "value">Font Atlasへ登録する文字の一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithRegisteredCharacters(string value) {

            _registeredCharacters = value;
            return this;

        }
        /// <summary>
        /// Fontを焼き込む基準のPixel高さを指定する。
        /// </summary>
        /// <param name = "value">Fontを焼き込む基準のPixel高さ</param>
        /// <returns>このBuilder</returns>
        public Builder WithSourcePixelHeight(float value) {

            SourcePixelHeight = value;
            _hasSourcePixelHeight = true;
            return this;

        }
        /// <summary>
        /// 文字Atlasの横Pixel数を指定する。
        /// </summary>
        /// <param name = "value">文字Atlasの横Pixel数</param>
        /// <returns>このBuilder</returns>
        public Builder WithAtlasWidth(uint value) {

            AtlasWidth = value;
            _hasAtlasWidth = true;
            return this;

        }
        /// <summary>
        /// 文字Atlasの縦Pixel数を指定する。
        /// </summary>
        /// <param name = "value">文字Atlasの縦Pixel数</param>
        /// <returns>このBuilder</returns>
        public Builder WithAtlasHeight(uint value) {

            AtlasHeight = value;
            _hasAtlasHeight = true;
            return this;

        }
        /// <summary>
        /// Glyphの間に置くPixel余白を指定する。
        /// </summary>
        /// <param name = "value">Glyphの間に置くPixel余白</param>
        /// <returns>このBuilder</returns>
        public Builder WithGlyphPadding(uint value) {

            GlyphPadding = value;
            _hasGlyphPadding = true;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのFontResource</returns>
        public FontResource Build() {

            List<string> missing = [];
            if (_assetPath is null) {

                missing.Add(nameof(AssetPath));

            }

            if (_fontAssetPath is null) {

                missing.Add(nameof(FontAssetPath));

            }

            if (_registeredCharacters is null) {

                missing.Add(nameof(RegisteredCharacters));

            }

            if (!_hasSourcePixelHeight) {

                missing.Add(nameof(SourcePixelHeight));

            }

            if (!_hasAtlasWidth) {

                missing.Add(nameof(AtlasWidth));

            }

            if (!_hasAtlasHeight) {

                missing.Add(nameof(AtlasHeight));

            }

            if (!_hasGlyphPadding) {

                missing.Add(nameof(GlyphPadding));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("FontResource.Builder missing: " + string.Join(", ", missing));

            }

            return new FontResource(this);

        }

    }

}
