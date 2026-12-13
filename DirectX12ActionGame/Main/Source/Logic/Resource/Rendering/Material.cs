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
    /// Shaderへ渡す名前付きの数値を保持する。
    /// </summary>
    private readonly Dictionary<string, float[]> _parameters = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Texture枠へ割り当てたゲーム側の描画先を保持する。
    /// </summary>
    private readonly Dictionary<string, RenderTexture> _renderTextures = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 頂点の種類ごとに差し替えた頂点シェーダーのPathを保持する。
    /// </summary>
    private readonly Dictionary<ModelVertexKind, string> _vertexShaders = new();
    /// <summary>
    /// native Materialを保持する。
    /// </summary>
    private NativeMaterial? _nativeMaterial;

    /// <summary>
    /// Asset Pathを取得する。
    /// </summary>
    public string AssetPath { get; }
    /// <summary>
    /// 使う組み込みShaderか差し替えたShaderを取得する。
    /// </summary>
    public ShaderReference Shader { get; }
    /// <summary>
    /// Texture枠の名前と画像のPathの組を取得する。
    /// </summary>
    public Dictionary<string, string> Textures { get; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Shaderへ渡す名前付きの数値を取得する。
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
    /// 元Slotの質感をどこまで引き継ぐかを取得する。
    /// </summary>
    public MaterialSurfaceInheritance SurfaceInheritance { get; private set; }
    /// <summary>
    /// 深度テストをするかを取得する。falseなら手前の物に隠れた所にも描く（独自PixelShaderのMaterialだけ）。
    /// </summary>
    public bool DepthTest { get; private set; } = true;
    /// <summary>
    /// 読むレイヤーの深度（段の番号のビットの組、段0がt7）を取得する。読むMaterialで描くModelがあるFrameはその段の深度を写す。
    /// </summary>
    public uint LayerDepthReads { get; private set; }
    /// <summary>
    /// 元SlotのTextureとDiffuse色を引き継ぐかを取得する。
    /// </summary>
    public bool InheritSurface => SurfaceInheritance != MaterialSurfaceInheritance.None;
    /// <summary>
    /// 元SlotがOpaqueの時だけ演出を表示するかを取得する。
    /// </summary>
    public bool OpaqueSurfaceOnly { get; private set; }
    /// <summary>
    /// 演出を重ねない元Slot名を取得する。
    /// </summary>
    public IReadOnlyList<string> ExcludedSourceSlots { get; private set; } = Array.Empty<string>();
    /// <summary>
    /// ステンシルの比較と書き込みを取得する。nullなら使わない。
    /// </summary>
    public MaterialStencil? Stencil { get; private set; }
    /// <summary>
    /// 頂点の種類ごとに差し替えた頂点シェーダーのPathを取得する。
    /// </summary>
    public IReadOnlyDictionary<ModelVertexKind, string> VertexShaders => _vertexShaders;

    /// <summary>
    /// Materialを初期化する。
    /// </summary>
    /// <param name="assetPath">AssetPack内のAsset Path</param>
    /// <param name="shader">適用するShader Resourceまたは設定</param>
    internal Material(string assetPath, ShaderReference shader) {

        AssetPath = assetPath;
        Shader = shader;

    }

    /// <summary>
    /// 非Instanced Modelの元Slotから質感をどこまで引き継ぐかを設定する。
    /// </summary>
    /// <param name="inheritance">引き継ぐ範囲</param>
    /// <returns>このMaterial</returns>
    public Material SetSurfaceInheritance(MaterialSurfaceInheritance inheritance) {

        SurfaceInheritance = inheritance;
        _nativeMaterial?.SetSurfaceInheritance(ToNativeSurfaceInheritance(inheritance));
        return this;

    }
    /// <summary>
    /// 深度テストをするかを設定する。独自PixelShaderのMaterialだけに効く。
    /// </summary>
    /// <param name="enabled">深度テストをするならtrue</param>
    /// <returns>このMaterial</returns>
    public Material SetDepthTest(bool enabled) {

        DepthTest = enabled;
        _nativeMaterial?.SetDepthTest(enabled);
        return this;

    }
    /// <summary>
    /// ステンシルの比較と書き込みを設定する。nullで使わない。ModelとBlitで描く時に効く。
    /// </summary>
    /// <param name="stencil">ステンシルの設定</param>
    /// <returns>このMaterial</returns>
    public Material SetStencil(MaterialStencil? stencil) {

        Stencil = stencil;
        _nativeMaterial?.SetStencil(stencil?.ToNative() ?? default);
        return this;

    }
    /// <summary>
    /// 頂点の種類ごとの頂点シェーダー（Pack内の.cso）を差し替える。空文字かnullで標準へ戻す。
    /// 頂点の入力の形は標準と同じで、出力はModelShaderCommon.hlsliのPSInputに合わせる。
    /// </summary>
    /// <param name="kind">頂点の種類</param>
    /// <param name="compiledAssetPath">頂点シェーダーのPath</param>
    /// <returns>このMaterial</returns>
    public Material SetVertexShader(ModelVertexKind kind, string? compiledAssetPath) {

        if (string.IsNullOrEmpty(compiledAssetPath)) {

            _vertexShaders.Remove(kind);

        }
        else {

            _vertexShaders[kind] = compiledAssetPath;

        }
        _nativeMaterial?.SetVertexShader((CoreVertexKind)kind, compiledAssetPath ?? string.Empty);
        return this;

    }
    /// <summary>
    /// 読むレイヤーの深度の段を設定する（段0がt7、段1がt8）。
    /// </summary>
    /// <param name="stages">読む段の番号のビットの組</param>
    /// <returns>このMaterial</returns>
    public Material SetLayerDepthReads(uint stages) {

        LayerDepthReads = stages;
        _nativeMaterial?.SetLayerDepthReads(stages);
        return this;

    }
    /// <summary>
    /// Model用のPSOをLoading中にCacheへ用意する。
    /// </summary>
    /// <param name="core">描画Core</param>
    /// <param name="useSkinning">Skinningを使用するか</param>
    public void PrepareForModel(CoreRuntime core, bool useSkinning) => Bind(core).Prepare(useSkinning, false);
    /// <summary>
    /// 元の合成とSlot名で演出対象を制限する。
    /// </summary>
    /// <param name="opaqueOnly">Opaqueだけを対象にするか</param>
    /// <param name="excludedSlots">除外するSlot名</param>
    /// <returns>このMaterial</returns>
    public Material SetSurfaceSelection(bool opaqueOnly, IEnumerable<string> excludedSlots) {

        ArgumentValidation.NotNull(excludedSlots);
        string[] names = excludedSlots.ToArray();
        if (names.Any(name => string.IsNullOrWhiteSpace(name) || name.Contains('\0'))) {

            throw new ArgumentException("除外する面のスロット名は空にせず、NUL文字を含めないでください。", nameof(excludedSlots));

        }

        OpaqueSurfaceOnly = opaqueOnly;
        ExcludedSourceSlots = Array.AsReadOnly(names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
        _nativeMaterial?.SetSurfaceSelection(OpaqueSurfaceOnly, ExcludedSourceSlots);
        return this;

    }
    /// <summary>
    /// Fullscreen用のPSOをLoading中にCacheへ用意する。
    /// </summary>
    /// <param name="core">描画Core</param>
    public void PrepareForFullscreen(CoreRuntime core) => Bind(core).Prepare(false, true);
    /// <summary>
    /// 投影用Materialと共有PSOをロード中に準備する。
    /// </summary>
    /// <param name="core">描画Core</param>
    public void PrepareForDecal(CoreRuntime core) {

        SettingsValidation.Require(Shader.Builtin == BuiltinShader.Decal || Shader.Custom is not null, "decal.shader",
            "BuiltinShader.Decalまたは独自のデカール用PixelShaderを指定してください。");
        SettingsValidation.Require(BlendMode != MaterialBlendMode.Opaque, "decal.blendMode", "合成方法にはTransparentまたはAdditiveを指定してください。");
        Bind(core).PrepareDecal();

    }
    /// <summary>
    /// 体の外側に縁を描くパスのPSOをロード中に準備する。
    /// </summary>
    /// <param name="core">描画Core</param>
    public void PrepareForModelScreen(CoreRuntime core) => Bind(core).PrepareModelScreen();
    /// <summary>
    /// 組み込みShaderを設定する。
    /// </summary>
    /// <param name="shader">適用するShader Resourceまたは設定</param>
    public Material SetShader(BuiltinShader shader) {

        if (shader == BuiltinShader.Sprite) {

            throw new NotSupportedException("BuiltinShader.Spriteはマテリアル用ではありません。SpriteRendererは専用の描画経路を使います。");

        }

        Shader.Builtin = shader;
        Shader.Custom = null;
        _nativeMaterial?.SetBuiltinShader(shader.ToString());
        return this;

    }
    /// <summary>
    /// Pack内の独自のPixel Shaderを設定する。
    /// </summary>
    /// <param name="customShader">Materialが使用するCustom Pixel Shader情報</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetShader(string customShader) {

        ArgumentException.ThrowIfNullOrWhiteSpace(customShader);
        string shaderPath = AssetPathUtility(customShader);
        if (!string.Equals(Path.GetExtension(shaderPath), ".cso", StringComparison.OrdinalIgnoreCase)) {

            throw new ArgumentException("独自のマテリアル用シェーダーにはコンパイル済みの.csoを指定してください。", nameof(customShader));

        }

        Shader.Builtin = null;
        Shader.Custom = shaderPath;
        if (_nativeMaterial is not null) {

            _nativeMaterial.SetCustomShader(shaderPath);

        }

        return this;

    }
    /// <summary>
    /// 名前の付いたTexture枠へ画像を設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="logicalPath">対象AssetのPath</param>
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
    /// Texture枠へゲーム側の描画先を割り当てる。base / shadow / specular / emission / normal以外の名前は任意名の枠になり、
    /// 独自ShaderではMaterialに名前を付けた順にregister(t0〜t7, space1)で読む（画像の枠が先、描画先の枠が後）。
    /// </summary>
    /// <param name="name">Texture枠の名前</param>
    /// <param name="renderTexture">読む描画先</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetTexture(string name, RenderTexture renderTexture) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(renderTexture);
        _renderTextures[name] = renderTexture;
        _nativeMaterial?.SetRenderTexture(name, renderTexture);
        return this;

    }
    /// <summary>
    /// Shaderへ渡す数値を名前で設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="value">Material float Parameterへ設定する値</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetFloat(string name, float value) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!float.IsFinite(value)) {

            throw new ArgumentOutOfRangeException(nameof(value), "指定された値が許容範囲外です。");

        }

        _parameters[name] = [value];
        _nativeMaterial?.SetFloat(name, value);
        return this;

    }
    /// <summary>
    /// Shaderへ渡す4成分の値を名前で設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="vector">Materialに渡す4成分の値</param>
    /// <returns>チェーンを続ける同じMaterial</returns>
    public Material SetVector4(string name, Vector4 vector) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        float[] value = [vector.X, vector.Y, vector.Z, vector.W];
        if (value.Any(component => !float.IsFinite(component))) {

            throw new ArgumentOutOfRangeException(nameof(vector), "指定された値が許容範囲外です。");

        }

        _parameters[name] = value;
        _nativeMaterial?.SetVector4(name, vector);
        return this;

    }
    /// <summary>
    /// このMaterialを使う面を描くかを設定する。
    /// </summary>
    /// <param name="visible">描画対象にする場合はtrue</param>
    /// <returns>設定を続けて指定できるこのMaterial</returns>
    public Material SetVisible(bool visible) {

        Visible = visible;
        _nativeMaterial?.SetVisible(visible);
        return this;

    }
    /// <summary>
    /// Blend Modeを設定する。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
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
    /// <param name="core">Coreの実行基盤</param>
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

                string customShaderPath = DataValidation.Required(Shader.Custom, "独自シェーダーのパスがありません。");
                nativeMaterial.SetCustomShader(customShaderPath);

            }
            if (Shader.Shadow is not null) {

                nativeMaterial.SetCustomShadowShader(Shader.Shadow);

            }

            foreach ( // name、logicalPathを保持する。
            (string name, string logicalPath) in Textures) {

                nativeMaterial.SetTexture(name, logicalPath);

            }
            foreach ( // name、renderTextureを保持する。
            (string name, RenderTexture renderTexture) in _renderTextures) {

                nativeMaterial.SetRenderTexture(name, renderTexture);

            }

            nativeMaterial.SetVisible(Visible);
            nativeMaterial.SetSurfaceInheritance(ToNativeSurfaceInheritance(SurfaceInheritance));
            nativeMaterial.SetDepthTest(DepthTest);
            nativeMaterial.SetLayerDepthReads(LayerDepthReads);
            nativeMaterial.SetSurfaceSelection(OpaqueSurfaceOnly, ExcludedSourceSlots);
            nativeMaterial.SetBlendMode(ToNativeBlendMode(BlendMode));
            if (Stencil is MaterialStencil stencil) {

                nativeMaterial.SetStencil(stencil.ToNative());

            }
            foreach ((ModelVertexKind kind, string path) in _vertexShaders) {

                nativeMaterial.SetVertexShader((CoreVertexKind)kind, path);

            }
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
    /// <param name="assets">Assetの読込元</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal static Material Load(CoreAssetReader assets, string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string normalizedPath = AssetPathUtility(logicalPath);
        DataNode root = DataSerializer.LoadNode(assets, normalizedPath);
        SettingsValidation.Require(root.TryGet("shader", out DataNode shaderJson) && shaderJson.Kind == DataKind.Object,
            normalizedPath, "シェーダーの設定オブジェクトを指定してください。");

        ShaderReference shader = new();
        if (shaderJson.TryGet("builtin", out DataNode builtinElement)) {

            string builtinName = builtinElement.Kind == DataKind.String ? builtinElement.AsString() : throw new InvalidDataException("組み込みシェーダー名が空です。");
            shader.Builtin = Enum.Parse<BuiltinShader>(builtinName, true);
            if (shader.Builtin == BuiltinShader.Sprite) {

                throw new InvalidDataException("MaterialではBuiltinShader.Spriteを使えません。SpriteRendererを使ってください。");

            }

        }

        if (shaderJson.TryGet("custom", out DataNode customElement)) {

            string customShaderPath = customElement.Kind == DataKind.String ? customElement.AsString() : throw new InvalidDataException("独自シェーダーのパスが空です。");
            shader.Custom = AssetPathUtility(customShaderPath);

        }

        if (shaderJson.TryGet("shadow", out DataNode shadowElement)) {

            string shadowPath = shadowElement.Kind == DataKind.String ? shadowElement.AsString() : throw new InvalidDataException("影用シェーダーのパスが空です。");
            shader.Shadow = AssetPathUtility(shadowPath);
            if (!string.Equals(Path.GetExtension(shader.Shadow), ".cso", StringComparison.OrdinalIgnoreCase) || !assets.Exists(shader.Shadow)) {

                throw new InvalidDataException($"影用シェーダーにはGameAssets.packにあるコンパイル済みの.csoを指定してください: {shader.Shadow}");

            }

        }

        // vertexに頂点の種類ごとの頂点シェーダーを書く（static・skinned・instanced・skinnedInstanced）。
        Dictionary<ModelVertexKind, string> vertexShaders = new();
        if (shaderJson.TryGet("vertex", out DataNode vertexNode)) {

            if (vertexNode.Kind != DataKind.Object) {

                throw new InvalidDataException("shader.vertexには頂点の種類ごとのシェーダーのオブジェクトを指定してください。");

            }
            foreach (KeyValuePair<string, DataNode> entry in vertexNode.Properties) {

                ModelVertexKind kind = Enum.Parse<ModelVertexKind>(entry.Key, true);
                string vertexPath = AssetPathUtility(entry.Value.AsString());
                if (!string.Equals(Path.GetExtension(vertexPath), ".cso", StringComparison.OrdinalIgnoreCase) || !assets.Exists(vertexPath)) {

                    throw new InvalidDataException($"頂点シェーダーにはGameAssets.packにあるコンパイル済みの.csoを指定してください: {vertexPath}");

                }
                vertexShaders[kind] = vertexPath;

            }

        }

        shader.Validate();
        if (!string.IsNullOrWhiteSpace(shader.Custom)) {

            if (!string.Equals(Path.GetExtension(shader.Custom), ".cso", StringComparison.OrdinalIgnoreCase)) {

                throw new InvalidDataException("独自のマテリアル用シェーダーにはコンパイル済みの.csoを指定してください。");

            }

            if (!assets.Exists(shader.Custom)) {

                throw new FileNotFoundException($"GameAssets.packに独自シェーダーが見つかりません: {shader.Custom}");

            }

        }

        Material material = new(normalizedPath, shader);
        foreach ((ModelVertexKind kind, string vertexPath) in vertexShaders) {

            material.SetVertexShader(kind, vertexPath);

        }
        if (root.TryGet("textures", out DataNode textures)) {

            if (textures.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.texturesにはオブジェクトを指定してください。");

            }

            foreach (KeyValuePair<string, DataNode> texture in textures.Properties) {

                string texturePath = texture.Value.Kind == DataKind.String ? texture.Value.AsString() : throw new InvalidDataException($"マテリアルのテクスチャパスが空です: {texture.Key}");
                material.Textures[texture.Key] = AssetPathUtility(texturePath);

            }

        }

        if (root.TryGet("parameters", out DataNode parameters)) {

            if (parameters.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.parametersにはオブジェクトを指定してください。");

            }

            foreach (KeyValuePair<string, DataNode> parameter in parameters.Properties) {

                material._parameters[parameter.Key] = ReadParameter(parameter.Key, parameter.Value);

            }

        }

        DataNode renderSettings = root;
        if (root.TryGet("renderSettings", out DataNode nestedRenderSettings)) {

            if (nestedRenderSettings.Kind != DataKind.Object) {

                throw new InvalidDataException("Material.renderSettingsにはオブジェクトを指定してください。");

            }

            renderSettings = nestedRenderSettings;

        }

        // inheritLightingはinheritSurfaceを前提に、照明に使う元の質感まで引き継ぐ。
        bool inheritSurface = renderSettings.TryGet("inheritSurface", out DataNode inheritance) && inheritance.AsBool();
        bool inheritLighting = renderSettings.TryGet("inheritLighting", out DataNode lighting) && lighting.AsBool();
        if (inheritLighting && !inheritSurface) {

            throw new InvalidDataException("inheritLightingを使う場合はinheritSurfaceもtrueにしてください。");

        }

        material.SetSurfaceInheritance(inheritLighting ? MaterialSurfaceInheritance.Lighting
            : inheritSurface ? MaterialSurfaceInheritance.BaseColor : MaterialSurfaceInheritance.None);

        // depthTest:falseは、手前の物に隠れた所にも描く独自Shaderだけで使える（遮られた人物のシルエット等）。
        if (renderSettings.TryGet("depthTest", out DataNode depthNode)) {

            if (!depthNode.AsBool() && material.Shader.Custom is null) {

                throw new InvalidDataException("depthTest:falseは独自のPixelShader（shader.custom）を持つMaterialだけで使えます。");

            }
            material.SetDepthTest(depthNode.AsBool());

        }
        // layerDepthsに読む段の番号を並べる（段0をt7、段1をt8で読む）。番号は描画パイプラインがCaptureLayerDepthで写すSlot。
        if (renderSettings.TryGet("layerDepths", out DataNode layerDepthNode)) {

            if (layerDepthNode.Kind != DataKind.Array) {

                throw new InvalidDataException("layerDepthsには段の番号の配列を指定してください。");

            }
            uint stages = 0;
            foreach (DataNode stage in layerDepthNode.Items) {

                uint index = stage.AsUInt();
                if (index > 1) {

                    throw new InvalidDataException("layerDepthsの段の番号は0か1で指定してください。");

                }
                stages |= 1u << (int)index;

            }
            material.SetLayerDepthReads(stages);

        }
        // stencilはreference（0〜255）と、compare・pass・fail・depthFail・readMask・writeMaskを書く。
        if (renderSettings.TryGet("stencil", out DataNode stencilNode)) {

            if (stencilNode.Kind != DataKind.Object || !stencilNode.TryGet("reference", out DataNode referenceNode)) {

                throw new InvalidDataException("stencilにはreferenceを持つオブジェクトを指定してください。");

            }
            material.SetStencil(new MaterialStencil(checked((byte)referenceNode.AsUInt()),
                ReadStencilEnum(stencilNode, "compare", StencilCompare.Always),
                ReadStencilEnum(stencilNode, "pass", StencilOperation.Keep),
                ReadStencilEnum(stencilNode, "fail", StencilOperation.Keep),
                ReadStencilEnum(stencilNode, "depthFail", StencilOperation.Keep),
                stencilNode.TryGet("readMask", out DataNode readMask) ? checked((byte)readMask.AsUInt()) : (byte)0xFF,
                stencilNode.TryGet("writeMask", out DataNode writeMask) ? checked((byte)writeMask.AsUInt()) : (byte)0xFF));

        }
        bool opaqueOnly = renderSettings.TryGet("opaqueSurfaceOnly", out DataNode opaqueNode) && opaqueNode.AsBool();
        string[] excluded = [];
        if (renderSettings.TryGet("excludedSourceSlots", out DataNode excludedNode)) {

            if (excludedNode.Kind != DataKind.Array) {

                throw new InvalidDataException("excludedSourceSlotsには文字列の配列を指定してください。");

            }

            excluded = excludedNode.Items.Select(node => node.AsString()).ToArray();

        }

        material.SetSurfaceSelection(opaqueOnly, excluded);
        if (renderSettings.TryGet("visible", out DataNode visibleElement)) {

            material.Visible = visibleElement.AsBool();

        }

        if (renderSettings.TryGet("blendMode", out DataNode blendModeElement)) {

            string blendMode = blendModeElement.Kind == DataKind.String ? blendModeElement.AsString() : throw new InvalidDataException("MaterialのBlendModeが空です。");
            material.BlendMode = Enum.Parse<MaterialBlendMode>(blendMode, true);

        }

        return material;

    }

    /// <summary>
    /// ステンシルの設定の列挙値を名前で読む。書かれていなければ既定値。
    /// </summary>
    /// <typeparam name="TEnum">列挙型</typeparam>
    /// <param name="node">stencilのオブジェクト</param>
    /// <param name="key">キー</param>
    /// <param name="fallback">既定値</param>
    /// <returns>読んだ値</returns>
    private static TEnum ReadStencilEnum<TEnum>(DataNode node, string key, TEnum fallback) where TEnum : struct, Enum =>
        node.TryGet(key, out DataNode value) ? Enum.Parse<TEnum>(value.AsString(), true) : fallback;
    /// <summary>
    /// Parameterを適用する。要素1つはfloat、3つはw=1のfloat4、4つはfloat4として渡す。
    /// </summary>
    /// <param name="nativeMaterial">Model SlotへBindするNative Material Resource</param>
    /// <param name="name">ApplyParameterで検索・設定する名前</param>
    /// <param name="value">ApplyParameterへ適用する値</param>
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

        throw new InvalidDataException($"対応していないマテリアルのパラメーターです: {name}");

    }
    /// <summary>
    /// Parameterの設定値を検証して読み取る。
    /// </summary>
    /// <param name="name">ReadParameterで検索・設定する名前</param>
    /// <param name="value">JSONのParameter値</param>
    /// <returns>float（要素1つ）、float3（要素3つ）、float4（要素4つ）のいずれか</returns>
    private static float[] ReadParameter(string name, DataNode value) {

        if (value.Kind == DataKind.Number) {

            float number = value.AsFloat();
            if (!float.IsFinite(number)) {

                throw new InvalidDataException($"マテリアルのパラメーターが有限値ではありません: {name}");

            }

            return[number];

        }

        if (value.Kind == DataKind.Array) {

            float[] values = value.AsFloatArray();
            if ((values.Length == 3 || values.Length == 4) && values.All(float.IsFinite)) {

                return values;

            }

        }

        throw new InvalidDataException($"マテリアルのパラメーターにはfloat、float3、float4を指定してください: {name}");

    }
    /// <summary>
    /// 合成方法を、C APIへ渡す値へ変える。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
    /// <returns>Native境界で使う合成方法の列挙値</returns>
    private static CoreBlendMode ToNativeBlendMode(MaterialBlendMode blendMode) => blendMode switch {

        MaterialBlendMode.Opaque => CoreBlendMode.CoreBlendMode_Opaque,
        MaterialBlendMode.Transparent => CoreBlendMode.CoreBlendMode_Transparent,
        MaterialBlendMode.Additive => CoreBlendMode.CoreBlendMode_Additive,
        _ => throw new ArgumentOutOfRangeException(nameof(blendMode), "指定された値が許容範囲外です。")

    };
    /// <summary>
    /// 元の質感を引き継ぐ範囲をNative形式へ変換する。
    /// </summary>
    /// <param name="inheritance">引き継ぐ範囲</param>
    /// <returns>Native境界で使う列挙値</returns>
    private static CoreSurfaceInheritance ToNativeSurfaceInheritance(MaterialSurfaceInheritance inheritance) => inheritance switch {

        MaterialSurfaceInheritance.None => CoreSurfaceInheritance.CoreSurfaceInheritance_None,
        MaterialSurfaceInheritance.BaseColor => CoreSurfaceInheritance.CoreSurfaceInheritance_BaseColor,
        MaterialSurfaceInheritance.Lighting => CoreSurfaceInheritance.CoreSurfaceInheritance_Lighting,
        _ => throw new ArgumentOutOfRangeException(nameof(inheritance), "指定された値が許容範囲外です。")

    };
    /// <summary>
    /// Material JSON内のAsset PathをGameAssets.pack内で使うPath表記へ正規化する。
    /// </summary>
    /// <param name="path">対象AssetのPath</param>
    /// <returns>Pack内で使う正規化済みのAsset Path</returns>
    private static string AssetPathUtility(string path) => Assets.AssetPath.Normalize(path);

}
