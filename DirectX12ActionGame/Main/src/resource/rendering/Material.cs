using System.Text.Json;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// MaterialBlendModeで使用する列挙値を定義する。
/// </summary>
public enum MaterialBlendMode
{
    Opaque,
    Transparent
}

/// <summary>
/// Shader、Texture、Parameter、Blend状態を共有Native Materialへ同期する。
/// </summary>
public sealed class Material : IDisposable
{
    /// <summary>
    /// Asset Pathを取得する。
    /// </summary>
    public string AssetPath { get; }
    /// <summary>
    /// Shaderを取得する。
    /// </summary>
    public ShaderReference Shader { get; }
    /// <summary>
    /// Texturesを取得する。
    /// </summary>
    public Dictionary<string, string> Textures { get; } =
        new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Parametersを取得する。
    /// </summary>
    public IReadOnlyDictionary<string, JsonElement> Parameters => _parameters;
    /// <summary>
    /// Visibleを取得または設定する。
    /// </summary>
    public bool Visible { get; private set; } = true;
    /// <summary>
    /// Blend Modeを取得または設定する。
    /// </summary>
    public MaterialBlendMode BlendMode { get; private set; } = MaterialBlendMode.Opaque;

    /// <summary>
    /// Shaderを設定する。
    /// </summary>
    /// <param name="shader">適用するShader Resourceまたは設定</param>
    public Material SetShader(BuiltinShader shader)
    {
        if (shader == BuiltinShader.Sprite)
        {
            throw new NotSupportedException(
                "BuiltinShader.Sprite is not a Material shader. SpriteRenderer uses the Sprite rendering path directly.");
        }
        Shader.Builtin = shader;
        Shader.Custom = null;
        _nativeMaterial?.SetBuiltinShader(shader.ToString());
        return this;
    }
    /// <summary>
    /// Shaderを設定する。
    /// </summary>
    /// <param name="customShader">Materialが使用するCustom Pixel Shader情報</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    public Material SetShader(string customShader)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customShader);
        /// <summary>
        /// shaderPathを保持する。
        /// </summary>
        string shaderPath = AssetPathUtility(customShader);
        if (!string.Equals(Path.GetExtension(shaderPath), ".cso", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Custom Material shader must reference a compiled .cso asset.", nameof(customShader));
        }
        Shader.Builtin = null;
        Shader.Custom = shaderPath;
        if (_nativeMaterial is not null)
        {
            _nativeMaterial.SetCustomShader(shaderPath);
        }
        return this;
    }
    /// <summary>
    /// Textureを設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    public Material SetTexture(string name, string logicalPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        /// <summary>
        /// normalizedPathを保持する。
        /// </summary>
        string normalizedPath = AssetPathUtility(logicalPath);
        Textures[name] = normalizedPath;
        _nativeMaterial?.SetTexture(name, normalizedPath);
        return this;
    }
    /// <summary>
    /// Floatを設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="value">Material float Parameterへ設定する値</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    public Material SetFloat(string name, float value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }
        _parameters[name] = JsonSerializer.SerializeToElement(value);
        _nativeMaterial?.SetFloat(name, value);
        return this;
    }
    /// <summary>
    /// Vector4を設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="z">Z成分</param>
    /// <param name="w">float4 ParameterのW成分</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    public Material SetVector4(string name, float x, float y, float z, float w)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        /// <summary>
        /// valueを保持する。
        /// </summary>
        float[] value = [x, y, z, w];
        if (value.Any(component => !float.IsFinite(component)))
        {
            throw new ArgumentOutOfRangeException(nameof(x));
        }
        _parameters[name] = JsonSerializer.SerializeToElement(value);
        _nativeMaterial?.SetVector4(name, x, y, z, w);
        return this;
    }
    /// <summary>
    /// Visibleを設定する。
    /// </summary>
    /// <param name="visible">描画対象にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    public Material SetVisible(bool visible)
    {
        Visible = visible;
        _nativeMaterial?.SetVisible(visible);
        return this;
    }
    /// <summary>
    /// Blend Modeを設定する。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
    public Material SetBlendMode(MaterialBlendMode blendMode)
    {
        BlendMode = blendMode;
        _nativeMaterial?.SetBlendMode(ToNativeBlendMode(blendMode));
        return this;
    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeMaterial?.Dispose();
        _nativeMaterial = null;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Materialを初期化する。
    /// </summary>
    /// <param name="assetPath">AssetPack内のAsset Path</param>
    /// <param name="shader">適用するShader Resourceまたは設定</param>
    internal Material(string assetPath, ShaderReference shader)
    {
        AssetPath = assetPath;
        Shader = shader;
    }
    /// <summary>
    /// 対象をNative Resourceへ接続する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    internal NativeMaterial Bind(CoreRuntime core)
    {
        if (_nativeMaterial is not null)
        {
            return _nativeMaterial;
        }

        /// <summary>
        /// nativeMaterialを保持する。
        /// </summary>
        NativeMaterial nativeMaterial = core.CreateMaterial();
        try
        {
            if (Shader.Builtin is BuiltinShader builtin)
            {
                nativeMaterial.SetBuiltinShader(builtin.ToString());
            }
            else
            {
                /// <summary>
                /// customShaderPathを保持する。
                /// </summary>
                string customShaderPath = Shader.Custom
                    ?? throw new InvalidDataException("Custom Shader path is missing.");
                nativeMaterial.SetCustomShader(customShaderPath);
            }

            foreach (
                /// <summary>
                /// name、logicalPathを保持する。
                /// </summary>
                (string name, string logicalPath) in Textures)
            {
                nativeMaterial.SetTexture(name, logicalPath);
            }
            nativeMaterial.SetVisible(Visible);
            nativeMaterial.SetBlendMode(ToNativeBlendMode(BlendMode));
            foreach (
                /// <summary>
                /// name、valueを保持する。
                /// </summary>
                (string name, JsonElement value) in _parameters)
            {
                ApplyParameter(nativeMaterial, name, value);
            }

            _nativeMaterial = nativeMaterial;
            return nativeMaterial;
        }
        catch
        {
            nativeMaterial.Dispose();
            throw;
        }
    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name="assets">Assetの読込元</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal static Material Load(
        IAssetReader assets,
        string logicalPath)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// normalizedPathを保持する。
        /// </summary>
        string normalizedPath = AssetPathUtility(logicalPath);
        /// <summary>
        /// documentを保持する。
        /// </summary>
        using JsonDocument document = JsonDocument.Parse(assets.ReadText(normalizedPath));
        /// <summary>
        /// rootを保持する。
        /// </summary>
        JsonElement root = document.RootElement;
        if (!root.TryGetProperty("shader", out JsonElement shaderJson) ||
            shaderJson.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException($"Material needs a shader object: {normalizedPath}");
        }

        /// <summary>
        /// shaderを保持する。
        /// </summary>
        ShaderReference shader = new();
        if (shaderJson.TryGetProperty("builtin", out JsonElement builtinElement))
        {
            /// <summary>
            /// builtinNameを保持する。
            /// </summary>
            string builtinName = builtinElement.GetString()
                ?? throw new InvalidDataException("Builtin Shader name is empty.");
            shader.Builtin = Enum.Parse<BuiltinShader>(builtinName, true);
            if (shader.Builtin == BuiltinShader.Sprite)
            {
                throw new InvalidDataException(
                    "BuiltinShader.Sprite is not supported by Material assets; use SpriteRenderer instead.");
            }
        }
        if (shaderJson.TryGetProperty("custom", out JsonElement customElement))
        {
            /// <summary>
            /// customShaderPathを保持する。
            /// </summary>
            string customShaderPath = customElement.GetString()
                ?? throw new InvalidDataException("Custom Shader path is empty.");
            shader.Custom = AssetPathUtility(customShaderPath);
        }
        shader.Validate();
        if (!string.IsNullOrWhiteSpace(shader.Custom))
        {
            if (!string.Equals(Path.GetExtension(shader.Custom), ".cso", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("Custom Material shader must reference a compiled .cso asset.");
            }
            if (!assets.Exists(shader.Custom))
            {
                throw new FileNotFoundException(
                    $"Custom Shader was not found in GameAssets.pack: {shader.Custom}");
            }
        }

        /// <summary>
        /// materialを保持する。
        /// </summary>
        Material material = new(normalizedPath, shader);
        if (root.TryGetProperty("textures", out JsonElement textures))
        {
            if (textures.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Material.textures must be an object.");
            }
            foreach (
                /// <summary>
                /// textureを保持する。
                /// </summary>
                JsonProperty texture in textures.EnumerateObject())
            {
                /// <summary>
                /// texturePathを保持する。
                /// </summary>
                string texturePath = texture.Value.GetString()
                    ?? throw new InvalidDataException($"Material texture path is empty: {texture.Name}");
                material.Textures[texture.Name] = AssetPathUtility(texturePath);
            }
        }
        if (root.TryGetProperty("parameters", out JsonElement parameters))
        {
            if (parameters.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Material.parameters must be an object.");
            }
            foreach (
                /// <summary>
                /// parameterを保持する。
                /// </summary>
                JsonProperty parameter in parameters.EnumerateObject())
            {
                ValidateParameter(parameter.Name, parameter.Value);
                material._parameters[parameter.Name] = parameter.Value.Clone();
            }
        }

        /// <summary>
        /// renderSettingsを保持する。
        /// </summary>
        JsonElement renderSettings = root;
        if (root.TryGetProperty("renderSettings", out JsonElement nestedRenderSettings))
        {
            if (nestedRenderSettings.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidDataException("Material.renderSettings must be an object.");
            }
            renderSettings = nestedRenderSettings;
        }
        if (renderSettings.TryGetProperty("visible", out JsonElement visibleElement))
        {
            material.Visible = visibleElement.GetBoolean();
        }
        if (renderSettings.TryGetProperty("blendMode", out JsonElement blendModeElement))
        {
            /// <summary>
            /// blendModeを保持する。
            /// </summary>
            string blendMode = blendModeElement.GetString()
                ?? throw new InvalidDataException("Material BlendMode is empty.");
            material.BlendMode = Enum.Parse<MaterialBlendMode>(blendMode, true);
        }
        return material;
    }

    /// <summary>
    /// parametersを保持する。
    /// </summary>
    private readonly Dictionary<string, JsonElement> _parameters =
        new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// native Materialを保持する。
    /// </summary>
    private NativeMaterial? _nativeMaterial;

    /// <summary>
    /// Parameterを適用する。
    /// </summary>
    /// <param name="nativeMaterial">Model SlotへBindするNative Material Resource</param>
    /// <param name="name">ApplyParameterで検索・設定する名前</param>
    /// <param name="value">ApplyParameterへ適用する値</param>
    private static void ApplyParameter(
        NativeMaterial nativeMaterial,
        string name,
        JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            nativeMaterial.SetFloat(name, value.GetSingle());
            return;
        }
        if (value.ValueKind == JsonValueKind.Array)
        {
            /// <summary>
            /// valuesを保持する。
            /// </summary>
            float[] values = value.EnumerateArray().Select(item => item.GetSingle()).ToArray();
            if (values.Length == 3)
            {
                nativeMaterial.SetVector4(name, values[0], values[1], values[2], 1.0f);
                return;
            }
            if (values.Length == 4)
            {
                nativeMaterial.SetVector4(name, values[0], values[1], values[2], values[3]);
                return;
            }
        }
        throw new InvalidDataException($"Unsupported Material parameter: {name}");
    }
    /// <summary>
    /// Parameterの設定値を検証する。
    /// </summary>
    /// <param name="name">ValidateParameterで検索・設定する名前</param>
    /// <param name="value">ValidateParameterへ適用する値</param>
    private static void ValidateParameter(string name, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Number)
        {
            if (!float.IsFinite(value.GetSingle()))
            {
                throw new InvalidDataException($"Material parameter is not finite: {name}");
            }
            return;
        }
        if (value.ValueKind == JsonValueKind.Array)
        {
            /// <summary>
            /// valuesを保持する。
            /// </summary>
            float[] values = value.EnumerateArray().Select(item => item.GetSingle()).ToArray();
            if ((values.Length == 3 || values.Length == 4) && values.All(float.IsFinite))
            {
                return;
            }
        }
        throw new InvalidDataException($"Material parameter must be float, float3, or float4: {name}");
    }
    /// <summary>
    /// Native Blend Mode形式へ値を変換する。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
    /// <returns>変換後の値を返す。</returns>
    private static CoreBlendMode ToNativeBlendMode(MaterialBlendMode blendMode) =>
        blendMode switch
        {
            MaterialBlendMode.Opaque => CoreBlendMode.CoreBlendMode_Opaque,
            MaterialBlendMode.Transparent => CoreBlendMode.CoreBlendMode_Transparent,
            _ => throw new ArgumentOutOfRangeException(nameof(blendMode))
        };
    /// <summary>
    /// Material JSON内のAsset PathをGameAssets.pack内で使うPath表記へ正規化する。
    /// </summary>
    /// <param name="path">対象AssetのPath</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    private static string AssetPathUtility(string path) => Assets.AssetPath.Normalize(path);
}
