using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// MaterialBlendModeで使用する列挙値を定義する。
/// </summary>
public enum MaterialBlendMode {

    Opaque = 0,
    Transparent = 1,
    Additive = 2

}

/// <summary>
/// Shader、Texture、Parameter、Blend状態を共有Native Materialへ同期する。
/// </summary>
public sealed class Material : IDisposable {

    /// <summary>
    /// parametersを保持する。
    /// </summary>
    private readonly Dictionary<string, float[]> _parameters = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// native Materialを保持する。
    /// </summary>
    private NativeMaterial? _nativeMaterial;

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
    public Dictionary<string, string> Textures { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Parametersを取得する。
    /// </summary>
    public IReadOnlyDictionary<string, float[]> Parameters => _parameters;
    /// <summary>
    /// Visibleを取得または設定する。
    /// </summary>
    public bool Visible { get; private set; } = true;
    /// <summary>
    /// Blend Modeを取得または設定する。
    /// </summary>
    public MaterialBlendMode BlendMode { get; private set; } = MaterialBlendMode.Opaque;
    /// <summary>
    /// 元SlotのTextureとDiffuse色を引き継ぐかを取得する。
    /// </summary>
    public bool InheritSurface { get; private set; }
    /// <summary>
    /// 元SlotがOpaqueの時だけ演出を表示するかを取得する。
    /// </summary>
    public bool OpaqueSurfaceOnly { get; private set; }
    /// <summary>
    /// 演出を重ねない元Slot名を取得する。
    /// </summary>
    public IReadOnlyList<string> ExcludedSourceSlots { get; private set; } = Array.Empty<string>();

    /// <summary>
    /// Materialを初期化する。
    /// </summary>
    /// <param name = "assetPath">AssetPack内のAsset Path</param>
    /// <param name = "shader">適用するShader Resourceまたは設定</param>
    internal Material(string assetPath, ShaderReference shader) {

        AssetPath = assetPath;
        Shader = shader;

    }

    /// <summary>
    /// 非Instanced Modelの元SlotからBaseTextureとDiffuse色を引き継ぐか設定する。
    /// </summary>
    /// <param name = "enabled">継承する場合はtrue</param>
    /// <returns>このMaterial</returns>
    public Material SetSurfaceInheritance(bool enabled) {

        InheritSurface = enabled;
        _nativeMaterial?.SetSurfaceInheritance(enabled);
        return this;

    }
    /// <summary>
    /// Model用のPSOをLoading中にCacheへ用意する。
    /// </summary>
    /// <param name = "core">描画Core</param>
    /// <param name = "useSkinning">Skinningを使用するか</param>
    public void PrepareForModel(CoreRuntime core, bool useSkinning) => Bind(core).Prepare(useSkinning, false);
    /// <summary>
    /// 元の合成とSlot名で演出対象を制限する。
    /// </summary>
    /// <param name = "opaqueOnly">Opaqueだけを対象にするか</param>
    /// <param name = "excludedSlots">除外するSlot名</param>
    /// <returns>このMaterial</returns>
    public Material SetSurfaceSelection(bool opaqueOnly, IEnumerable<string> excludedSlots) {

        ArgumentNullException.ThrowIfNull(excludedSlots);
        string[] names = excludedSlots.ToArray();
        if (names.Any(name => string.IsNullOrWhiteSpace(name) || name.Contains('\0'))) {

            throw new ArgumentException("Surface exclusion needs nonempty slot names without NUL.", nameof(excludedSlots));

        }

        OpaqueSurfaceOnly = opaqueOnly;
        ExcludedSourceSlots = Array.AsReadOnly(names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        _nativeMaterial?.SetSurfaceSelection(OpaqueSurfaceOnly, ExcludedSourceSlots);
        return this;

    }
    /// <summary>
    /// Fullscreen用のPSOをLoading中にCacheへ用意する。
    /// </summary>
    /// <param name = "core">描画Core</param>
    public void PrepareForFullscreen(CoreRuntime core) => Bind(core).Prepare(false, true);
    /// <summary>
    /// 投影用Materialと共有PSOをロード中に準備する。
    /// </summary>
    /// <param name="core">描画Core</param>
    public void PrepareForDecal(CoreRuntime core) {

        SettingsValidation.Require(Shader.Builtin == BuiltinShader.Decal || Shader.Custom is not null, "decal.shader", "BuiltinShader.Decal or a custom decal PixelShader required");
        SettingsValidation.Require(BlendMode != MaterialBlendMode.Opaque, "decal.blendMode", "Transparent or Additive blending required");
        Bind(core).PrepareDecal();

    }
    /// <summary>
    /// Shaderを設定する。
    /// </summary>
    /// <param name = "shader">適用するShader Resourceまたは設定</param>
    public Material SetShader(BuiltinShader shader) {

        if (shader == BuiltinShader.Sprite) {

            throw new NotSupportedException("BuiltinShader.Sprite is not a Material shader. SpriteRenderer uses the Sprite rendering path directly.");

        }

        Shader.Builtin = shader;
        Shader.Custom = null;
        _nativeMaterial?.SetBuiltinShader(shader.ToString());
        return this;

    }
    /// <summary>
    /// Shaderを設定する。
    /// </summary>
    /// <param name = "customShader">Materialが使用するCustom Pixel Shader情報</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetShader(string customShader) {

        ArgumentException.ThrowIfNullOrWhiteSpace(customShader);
        string shaderPath = AssetPathUtility(customShader);
        if (!string.Equals(Path.GetExtension(shaderPath), ".cso", StringComparison.OrdinalIgnoreCase)) {

            throw new ArgumentException("Custom Material shader must reference a compiled .cso asset.", nameof(customShader));

        }

        Shader.Builtin = null;
        Shader.Custom = shaderPath;
        if (_nativeMaterial is not null) {

            _nativeMaterial.SetCustomShader(shaderPath);

        }

        return this;

    }
    /// <summary>
    /// Textureを設定する。
    /// </summary>
    /// <param name = "name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetTexture(string name, string logicalPath) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(logicalPath);
        string normalizedPath = AssetPathUtility(logicalPath);
        Textures[name] = normalizedPath;
        _nativeMaterial?.SetTexture(name, normalizedPath);
        return this;

    }
    /// <summary>
    /// Floatを設定する。
    /// </summary>
    /// <param name = "name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name = "value">Material float Parameterへ設定する値</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetFloat(string name, float value) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!float.IsFinite(value)) {

            throw new ArgumentOutOfRangeException(nameof(value));

        }

        _parameters[name] = [value];
        _nativeMaterial?.SetFloat(name, value);
        return this;

    }
    /// <summary>
    /// Vector4を設定する。
    /// </summary>
    /// <param name = "name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name = "vector">Materialに渡す4成分の値</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetVector4(string name, Vector4 vector) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        float[] value = [vector.X, vector.Y, vector.Z, vector.W];
        if (value.Any(component => !float.IsFinite(component))) {

            throw new ArgumentOutOfRangeException(nameof(vector));

        }

        _parameters[name] = value;
        _nativeMaterial?.SetVector4(name, vector);
        return this;

    }
    /// <summary>
    /// Visibleを設定する。
    /// </summary>
    /// <param name = "visible">描画対象にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    public Material SetVisible(bool visible) {

        Visible = visible;
        _nativeMaterial?.SetVisible(visible);
        return this;

    }
    /// <summary>
    /// Blend Modeを設定する。
    /// </summary>
    /// <param name = "blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
    public Material SetBlendMode(MaterialBlendMode blendMode) {

        BlendMode = blendMode;
        _nativeMaterial?.SetBlendMode(ToNativeBlendMode(blendMode));
        return this;

    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeMaterial?.Dispose();
        _nativeMaterial = null;
        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// 対象をNative Resourceへ接続する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    internal NativeMaterial Bind(CoreRuntime core) {

        if (_nativeMaterial is not null) {

            return _nativeMaterial;

        }

        NativeMaterial nativeMaterial = core.CreateMaterial();
        try {

            if (Shader.Builtin is BuiltinShader builtin) {

                nativeMaterial.SetBuiltinShader(builtin.ToString());

            }
            else {

                string customShaderPath = DataValidation.Required(Shader.Custom, "Custom Shader path is missing.");
                nativeMaterial.SetCustomShader(customShaderPath);

            }

            foreach ( // name、logicalPathを保持する。
            (string name, string logicalPath) in Textures) {

                nativeMaterial.SetTexture(name, logicalPath);

            }

            nativeMaterial.SetVisible(Visible);
            nativeMaterial.SetSurfaceInheritance(InheritSurface);
            nativeMaterial.SetSurfaceSelection(OpaqueSurfaceOnly, ExcludedSourceSlots);
            nativeMaterial.SetBlendMode(ToNativeBlendMode(BlendMode));
            foreach ( // name、valueを保持する。
            (string name, float[] value) in _parameters) {

                ApplyParameter(nativeMaterial, name, value);

            }

            _nativeMaterial = nativeMaterial;
            return nativeMaterial;

        }
        catch {

            nativeMaterial.Dispose();
            throw;

        }

    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name = "assets">Assetの読込元</param>
    /// <param name = "logicalPath">対象AssetのPath</param>
    internal static Material Load(CoreAssetReader assets, string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string normalizedPath = AssetPathUtility(logicalPath);
        DataNode root = DataSerializer.LoadNode(assets, normalizedPath);
        SettingsValidation.Require(root.TryGet("shader", out DataNode shaderJson) && shaderJson.Kind == DataKind.Object, normalizedPath, "shader object required");

        ShaderReference shader = new();
        if (shaderJson.TryGet("builtin", out DataNode builtinElement)) {

            string builtinName = builtinElement.Kind == DataKind.String ? builtinElement.AsString() : throw new InvalidDataException("Builtin Shader name is empty.");
            shader.Builtin = Enum.Parse<BuiltinShader>(builtinName, true);
            if (shader.Builtin == BuiltinShader.Sprite) {

                throw new InvalidDataException("BuiltinShader.Sprite is not supported by Material assets; use SpriteRenderer instead.");

            }

        }

        if (shaderJson.TryGet("custom", out DataNode customElement)) {

            string customShaderPath = customElement.Kind == DataKind.String ? customElement.AsString() : throw new InvalidDataException("Custom Shader path is empty.");
            shader.Custom = AssetPathUtility(customShaderPath);

        }

        shader.Validate();
        if (!string.IsNullOrWhiteSpace(shader.Custom)) {

            if (!string.Equals(Path.GetExtension(shader.Custom), ".cso", StringComparison.OrdinalIgnoreCase)) {

                throw new InvalidDataException("Custom Material shader must reference a compiled .cso asset.");

            }

            if (!assets.Exists(shader.Custom)) {

                throw new FileNotFoundException($"Custom Shader was not found in GameAssets.pack: {shader.Custom}");

            }

        }

        Material material = new(normalizedPath, shader);
        if (root.TryGet("textures", out DataNode textures)) {

            if (textures.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.textures must be an object.");

            }

            foreach (KeyValuePair<string, DataNode> texture in textures.Properties) {

                string texturePath = texture.Value.Kind == DataKind.String ? texture.Value.AsString() : throw new InvalidDataException($"Material texture path is empty: {texture.Key}");
                material.Textures[texture.Key] = AssetPathUtility(texturePath);

            }

        }

        if (root.TryGet("parameters", out DataNode parameters)) {

            if (parameters.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.parameters must be an object.");

            }

            foreach (KeyValuePair<string, DataNode> parameter in parameters.Properties) {

                material._parameters[parameter.Key] = ReadParameter(parameter.Key, parameter.Value);

            }

        }

        DataNode renderSettings = root;
        if (root.TryGet("renderSettings", out DataNode nestedRenderSettings)) {

            if (nestedRenderSettings.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.renderSettings must be an object.");

            }

            renderSettings = nestedRenderSettings;

        }

        if (renderSettings.TryGet("inheritSurface", out DataNode inheritance)) {

            material.SetSurfaceInheritance(inheritance.AsBool());

        }

        bool opaqueOnly = renderSettings.TryGet("opaqueSurfaceOnly", out DataNode opaqueNode) && opaqueNode.AsBool();
        string[] excluded = [];
        if (renderSettings.TryGet("excludedSourceSlots", out DataNode excludedNode)) {

            if (excludedNode.Kind != DataKind.Array) {

                throw new InvalidDataException("excludedSourceSlots must be a string array.");

            }

            excluded = excludedNode.Items.Select(node => node.AsString()).ToArray();

        }

        material.SetSurfaceSelection(opaqueOnly, excluded);
        if (renderSettings.TryGet("visible", out DataNode visibleElement)) {

            material.Visible = visibleElement.AsBool();

        }

        if (renderSettings.TryGet("blendMode", out DataNode blendModeElement)) {

            string blendMode = blendModeElement.Kind == DataKind.String ? blendModeElement.AsString() : throw new InvalidDataException("Material BlendMode is empty.");
            material.BlendMode = Enum.Parse<MaterialBlendMode>(blendMode, true);

        }

        return material;

    }

    /// <summary>
    /// Parameterを適用する。要素1つはfloat、3つはw=1のfloat4、4つはfloat4として渡す。
    /// </summary>
    /// <param name = "nativeMaterial">Model SlotへBindするNative Material Resource</param>
    /// <param name = "name">ApplyParameterで検索・設定する名前</param>
    /// <param name = "value">ApplyParameterへ適用する値</param>
    private static void ApplyParameter(NativeMaterial nativeMaterial, string name, float[] value) {

        switch (value.Length) {

            case 1:
                nativeMaterial.SetFloat(name, value[0]);
                return;
            case 3:
                nativeMaterial.SetVector4(name, new Vector4(value[0], value[1], value[2], 1.0f));
                return;
            case 4:
                nativeMaterial.SetVector4(name, new Vector4(value[0], value[1], value[2], value[3]));
                return;

        }

        throw new InvalidDataException($"Unsupported Material parameter: {name}");

    }
    /// <summary>
    /// Parameterの設定値を検証して読み取る。
    /// </summary>
    /// <param name = "name">ReadParameterで検索・設定する名前</param>
    /// <param name = "value">JSONのParameter値</param>
    /// <returns>float（要素1つ）、float3（要素3つ）、float4（要素4つ）のいずれか</returns>
    private static float[] ReadParameter(string name, DataNode value) {

        if (value.Kind == DataKind.Number) {

            float number = value.AsFloat();
            if (!float.IsFinite(number)) {

                throw new InvalidDataException($"Material parameter is not finite: {name}");

            }

            return[number];

        }

        if (value.Kind == DataKind.Array) {

            float[] values = value.AsFloatArray();
            if ((values.Length == 3 || values.Length == 4) && values.All(float.IsFinite)) {

                return values;

            }

        }

        throw new InvalidDataException($"Material parameter must be float, float3, or float4: {name}");

    }
    /// <summary>
    /// Native Blend Mode形式へ値を変換する。
    /// </summary>
    /// <param name = "blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
    /// <returns>Native境界で使う合成方法の列挙値</returns>
    private static CoreBlendMode ToNativeBlendMode(MaterialBlendMode blendMode) => blendMode switch {

        MaterialBlendMode.Opaque => CoreBlendMode.CoreBlendMode_Opaque,
        MaterialBlendMode.Transparent => CoreBlendMode.CoreBlendMode_Transparent,
        MaterialBlendMode.Additive => CoreBlendMode.CoreBlendMode_Additive,
        _ => throw new ArgumentOutOfRangeException(nameof(blendMode))

    };
    /// <summary>
    /// Material JSON内のAsset PathをGameAssets.pack内で使うPath表記へ正規化する。
    /// </summary>
    /// <param name = "path">対象AssetのPath</param>
    /// <returns>Pack内で使う正規化済みのAsset Path</returns>
    private static string AssetPathUtility(string path) => Assets.AssetPath.Normalize(path);

}
