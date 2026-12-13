using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ModelRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
public abstract class ModelRenderer : Component, IScenePreparation {

    /// <summary>
    /// Model Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string model = string.Empty;
    /// <summary>
    /// 旧単一Material指定のAsset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string? material = null;
    /// <summary>
    /// Material SlotごとのAsset Pathを保持する。
    /// </summary>
    [SerializeField]
    private List<string?> materials = [];
    /// <summary>
    /// GPU Instancingを使用するかを保持する。
    /// </summary>
    [SerializeField]
    private bool instancing = false;
    /// <summary>
    /// 生成時の座標を固定し、毎FrameのNativeへの座標再送を省くかを保持する。
    /// </summary>
    [SerializeField]
    private bool staticTransform = false;
    /// <summary>
    /// このModelの属するレイヤー（GameLayers、当たり判定と共通の表）を保持する。設定では名前の配列で書ける（例：["Prop"]）。
    /// 描画パイプラインがレイヤーで分けて描く段（GameRenderPipelineではPropとEnvironment）に入ると、その段の深度に含まれ、デカールを受け、遮られた人物のシルエットの基準になる。
    /// </summary>
    [SerializeField]
    private LayerMask layers = GameLayers.Environment;
    /// <summary>
    /// このModelが平行光源の影を落とすかを保持する。屋内を覆う屋根などはfalseにする。
    /// </summary>
    [SerializeField]
    private bool castsShadows = true;
    /// <summary>
    /// 0ならAsset設定を使い、正値なら元座標をmへ変換する倍率を保持する。
    /// </summary>
    [SerializeField]
    private float sourceUnitScale = 0;

    /// <summary>
    /// Native Modelを保持する。
    /// </summary>
    private NativeModel? _nativeModel;
    /// <summary>
    /// このModelのパス（本体と重ねて描くパス）の一覧を保持する。最初に使った時に作る。
    /// </summary>
    private ModelPassSet? _passes;
    /// <summary>
    /// Legacy Materialを保持する。
    /// </summary>
    private Rendering.Material? _legacyMaterial;
    /// <summary>
    /// Resolved Materialsを保持する。
    /// </summary>
    private readonly List<Rendering.Material?> _resolvedMaterials = [];
    /// <summary>
    /// RuntimeのSlot差し替えを保持する。値nullは明示的にModel既定Materialへ戻した状態。
    /// </summary>
    private readonly Dictionary<int, Rendering.Material?> _runtimeMaterialOverrides = [];
    /// <summary>
    /// Texture準備完了後にNativeへ反映するRuntime Material Slotを保持する。
    /// </summary>
    private readonly HashSet<int> _pendingRuntimeMaterialSlots = [];

    /// <summary>
    /// Sceneの表示開始に必要な準備が完了したかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => IsReady;

    /// <summary>
    /// 生成時の座標で固定するかを取得または設定する。Native生成後は変更できない。
    /// </summary>
    public bool StaticTransform {

        get => staticTransform;
        set {

            if (_nativeModel is not null && value != staticTransform) {

                throw new InvalidOperationException("StaticTransformはモデルの作成前に設定してください。");

            }
            staticTransform = value;

        }

    }
    /// <summary>
    /// 属するレイヤー（GameLayers）を取得または設定する。
    /// </summary>
    public LayerMask Layers {

        get => layers;
        set {

            if (layers == value) {

                return;

            }
            layers = value;
            _nativeModel?.SetLayers(value);

        }

    }
    /// <summary>
    /// 平行光源の影を落とすかを取得または設定する。
    /// </summary>
    public bool CastsShadows {

        get => castsShadows;
        set {

            if (castsShadows == value) {

                return;

            }
            _nativeModel?.SetCastsShadows(value);
            castsShadows = value;

        }

    }
    /// <summary>
    /// このModelのパス（番号0の本体と、同じ姿勢のまま重ねて描くパス）の一覧を取得する。
    /// 本体のMaterial・描画層・描く順番・色の上書きはPasses.Main、輪郭・強調・シルエットなどはPasses.Add()で借りたパスで設定する。
    /// </summary>
    public ModelPassSet Passes {

        get {

            if (_passes is null) {

                // 描画側のModelが先にできていれば、作った一覧をすぐつなぐ（後から使い始めた部品の変更も描画側へ届く）。
                _passes = new ModelPassSet(() => Core, UsesSkinning);
                if (_nativeModel is not null) {

                    _passes.Attach(_nativeModel);

                }

            }
            return _passes;

        }

    }
    /// <summary>
    /// 生成前に指定する元座標の単位倍率を取得または設定する。0はAsset設定を使う。
    /// </summary>
    public float SourceUnitScale {

        get => sourceUnitScale;
        set {

            if (_nativeModel is not null || !float.IsFinite(value) || value < 0) {

                throw new InvalidOperationException("モデルの作成前にSourceUnitScaleへ0以上の有限値を指定してください。");

            }
            sourceUnitScale = value;

        }

    }

    /// <summary>
    /// Uses Skinningを取得する。
    /// </summary>
    protected virtual bool UsesSkinning => false;
    /// <summary>
    /// Morph Target付きで読み込むかを取得する。
    /// </summary>
    protected virtual bool UsesMorphTargets => false;
    /// <summary>
    /// Uses Swayを取得する。
    /// </summary>
    protected virtual bool UsesSway => false;
    /// <summary>
    /// Initial Animationを取得する。
    /// </summary>
    protected virtual string? InitialAnimation => null;

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeModel is not null;
    /// <summary>
    /// 汎用Snapshotの表示Pose取得元を取得する。
    /// </summary>
    internal NativeModel PoseSource => RequireNativeModel();
    /// <summary>
    /// SnapshotのAsset一致検証に使うPathを取得する。
    /// </summary>
    internal string PoseAssetPath => model;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(model, $"{GetType().Name}.model");
        SettingsValidation.Number(sourceUnitScale, $"{GetType().Name}.sourceUnitScale", 0.0f);

        Assets.LoadModelAsync(logicalPath: model, useSkinning: UsesSkinning, useMorphTargets: UsesMorphTargets);
        // Material JSON自体は小さいためここで解析し、参照Textureだけを非同期Decodeへ送る。
        _legacyMaterial = ResolveMaterial(material);
        _resolvedMaterials.Clear();
        for (int slotIndex = 0; slotIndex < materials.Count; ++slotIndex) {

            _resolvedMaterials.Add(ResolveMaterial(materials[slotIndex]));

        }

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeModel is not null) {

            ApplyPendingRuntimeMaterials();
            return;

        }

        Assets.ThrowIfModelLoadFailed(logicalPath: model, useSkinning: UsesSkinning, useMorphTargets: UsesMorphTargets);
        ThrowIfMaterialTextureLoadFailed(_legacyMaterial);
        for (int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex) {

            ThrowIfMaterialTextureLoadFailed(_resolvedMaterials[slotIndex]);

        }

        if (!Assets.IsModelLoaded(logicalPath: model, useSkinning: UsesSkinning,
            useMorphTargets: UsesMorphTargets) || !AreMaterialTexturesLoaded(_legacyMaterial) || _resolvedMaterials.Any(material => !AreMaterialTexturesLoaded(material))) {

            return;

        }

        // Assimp/WICのCPU処理が終わった後に、GPU ResourceだけをMain Threadで確定する。
        _nativeModel = Core.CreateModel(new ModelCreation() { ConfigAssetPath = model, InstanceName = GameObject.Name,
            Transform = GameObject.Transform, InitialAnimation = InitialAnimation, UseInstancing = instancing,
            UseSkinning = UsesSkinning, UseMorphTargets = UsesMorphTargets, UseSway = UsesSway, SourceUnitScale = sourceUnitScale });
        _nativeModel.SetLayers(layers);
        _nativeModel.SetCastsShadows(castsShadows);
        // 生成前に設定したパスの値をまとめて渡す。
        _passes?.Attach(_nativeModel);
        // 旧SchemaのMaterial PropertyはMaterial Slot 0として扱う。
        if (_legacyMaterial is not null) {

            _nativeModel.SetMaterial(0, _legacyMaterial.Bind(Core));

        }

        for (int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex) {

            Rendering.Material? material = _resolvedMaterials[slotIndex];
            if (material is not null) {

                _nativeModel.SetMaterial(slotIndex, material.Bind(Core));

            }

        }

        foreach ((int materialSlot, Rendering.Material? material) in _runtimeMaterialOverrides) {

            if (material is null) {

                _nativeModel.ResetMaterial(materialSlot);
                _pendingRuntimeMaterialSlots.Remove(materialSlot);

            }
            else if (AreMaterialTexturesLoaded(material)) {

                _nativeModel.SetMaterial(materialSlot, material.Bind(Core));
                _pendingRuntimeMaterialSlots.Remove(materialSlot);

            }

        }

        _nativeModel.SetEnabled(IsEffectivelyActive);

    }
    /// <summary>
    /// Sway / Physics Stepより前に最新Model TransformをNativeへ同期する。
    /// </summary>
    public override void PrePhysicsUpdate() {

        SyncTransformToNative();

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render() {

        SyncTransformToNative();

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeModel?.Dispose();
        _nativeModel = null;
        _legacyMaterial = null;
        _resolvedMaterials.Clear();
        _runtimeMaterialOverrides.Clear();
        _pendingRuntimeMaterialSlots.Clear();

    }
    /// <summary>
    /// 現在このModel Slotへ割り当てている共有Materialを取得する。
    /// nullはModel Asset既定Materialを使用していることを表す。
    /// </summary>
    /// <param name="materialSlot">0始まりのModel Material Slot</param>
    /// <returns>Runtime差し替えまたはScene設定の共有Material。既定Materialならnull</returns>
    public Rendering.Material? GetMaterial(int materialSlot) {

        ArgumentValidation.Nonnegative(materialSlot);
        if (_runtimeMaterialOverrides.TryGetValue(materialSlot, out Rendering.Material? runtimeMaterial)) {

            return runtimeMaterial;

        }

        if (materialSlot < _resolvedMaterials.Count && _resolvedMaterials[materialSlot] is not null) {

            return _resolvedMaterials[materialSlot];

        }

        return materialSlot == 0 ? _legacyMaterial : null;

    }
    /// <summary>
    /// 指定Model SlotへMaterialを差し替える。AssetManagerから取得したMaterialは共有Objectなので、
    /// Material.SetTexture/SetFloat等の変更は同じMaterialを参照する他Modelにも反映される。
    /// </summary>
    /// <param name="materialSlot">0始まりのModel Material Slot</param>
    /// <param name="material">割り当てる共有Material</param>
    public void SetMaterial(int materialSlot, Rendering.Material material) {

        ArgumentValidation.Nonnegative(materialSlot);
        ArgumentValidation.NotNull(material);
        foreach (string texturePath in material.Textures.Values) {

            Assets.LoadTextureAsync(texturePath);

        }

        _runtimeMaterialOverrides[materialSlot] = material;
        _pendingRuntimeMaterialSlots.Add(materialSlot);
        if (_nativeModel is not null && AreMaterialTexturesLoaded(material)) {

            _nativeModel.SetMaterial(materialSlot, material.Bind(Core));
            _pendingRuntimeMaterialSlots.Remove(materialSlot);

        }

    }
    /// <summary>
    /// 指定Model SlotのRuntime/Scene Material差し替えを解除し、Model Asset既定Materialへ戻す。
    /// </summary>
    /// <param name="materialSlot">0始まりのModel Material Slot</param>
    public void ResetMaterial(int materialSlot) {

        ArgumentValidation.Nonnegative(materialSlot);
        _runtimeMaterialOverrides[materialSlot] = null;
        _pendingRuntimeMaterialSlots.Remove(materialSlot);
        _nativeModel?.ResetMaterial(materialSlot);

    }
    /// <summary>
    /// 共有Model Assetから物理・SwayなしのPose固定用Instanceを作る。
    /// </summary>
    /// <param name="name">Instanceの識別名</param>
    /// <returns>呼び出し側が所有する非表示Snapshot</returns>
    public ModelPoseSnapshot CreateModelPoseSnapshot(string name) {

        RequireNativeModel();
        NativeModel snapshot = Core.CreateModel(new ModelCreation() { ConfigAssetPath = model, InstanceName = name,
            Transform = GameObject.Transform, InitialAnimation = null, UseInstancing = false,
            UseSkinning = UsesSkinning, UseMorphTargets = UsesMorphTargets, UseSway = false, SourceUnitScale = sourceUnitScale });
        snapshot.SetEnabled(false);
        snapshot.SetLayers(layers);
        // 既定素材は同じAssetから共有し、SceneとRuntimeのSlot指定もSnapshotへ引き継ぐ。
        foreach (int slot in Enumerable.Range(0, Math.Max(1, _resolvedMaterials.Count)).Concat(_runtimeMaterialOverrides.Keys).Distinct()) {

            Rendering.Material? shared = GetMaterial(slot);
            if (shared is not null) {

                snapshot.SetMaterial(slot, shared.Bind(Core));

            }

        }

        return new ModelPoseSnapshot.Builder().WithModel(snapshot).WithCore(Core).WithUsesSkinning(UsesSkinning).WithAssetPath(model).Build();

    }

    /// <summary>
    /// GameObject.ActiveまたはEnabled変更をNative Modelの描画参加状態へ即時反映する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        _nativeModel?.SetEnabled(active);

    }

    /// <summary>
    /// 未開始の描画部品へModelとMaterial一覧を設定する。
    /// </summary>
    /// <param name="modelPath">Model設定のPack内Path</param>
    /// <param name="materialPaths">Slot順のMaterial一覧</param>
    /// <param name="useInstancing">GPU Instancingを使用するか</param>
    internal void ConfigureAsset(string modelPath, IReadOnlyList<string> materialPaths, bool useInstancing) {

        if (model.Length > 0 || string.IsNullOrWhiteSpace(modelPath)) {

            throw new InvalidOperationException("ConfigureAssetには未作成のレンダラーとモデルのパスが必要です。");

        }
        model = modelPath;
        materials = materialPaths.Select(path => (string?)path).ToList();
        instancing = useInstancing;

    }
    /// <summary>
    /// 動くModelだけ現在Transformを同期する。固定Modelは生成時に渡した座標を使う。
    /// </summary>
    internal void SyncTransformToNative() {

        if (!staticTransform) {

            _nativeModel?.SetTransform(GameObject.Transform);

        }

    }
    /// <summary>
    /// Debug表示に出す、ModelとTextureの読み込みの状態を取得する。
    /// </summary>
    internal string GetLoadDebugStatus() {

        List<string> states = [$"Model={Assets.GetModelLoadState(logicalPath: model, useSkinning: UsesSkinning,
            useMorphTargets: UsesMorphTargets)}"];
        AppendMaterialTextureStates(states, _legacyMaterial);
        for (int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex) {

            AppendMaterialTextureStates(states, _resolvedMaterials[slotIndex]);

        }

        return string.Join(", ", states);

    }

    /// <summary>
    /// 利用可能なNative Modelを取得し、未生成または無効な状態なら例外にする。
    /// </summary>
    /// <returns>取得したNativeModelを返す。</returns>
    private protected NativeModel RequireNativeModel() => _nativeModel ?? throw new InvalidOperationException($"{GetType().Name}のNativeモデルは読み込み中か、まだ開始されていません。");
    /// <summary>
    /// Runtimeで指定されたMaterialのTexture準備完了後、Native Slotへ差し替えを反映する。
    /// </summary>
    private void ApplyPendingRuntimeMaterials() {

        foreach (int materialSlot in _pendingRuntimeMaterialSlots.ToArray()) {

            Rendering.Material? material = _runtimeMaterialOverrides[materialSlot];
            if (material is null) {

                _pendingRuntimeMaterialSlots.Remove(materialSlot);
                continue;

            }

            ThrowIfMaterialTextureLoadFailed(material);
            if (AreMaterialTexturesLoaded(material)) {

                RequireNativeModel().SetMaterial(materialSlot, material.Bind(Core));
                _pendingRuntimeMaterialSlots.Remove(materialSlot);

            }

        }

    }
    /// <summary>
    /// Materialを解決する。
    /// </summary>
    /// <param name="materialPath">materialのLogical PathまたはFile Path</param>
    private Rendering.Material? ResolveMaterial(string? materialPath) {

        if (string.IsNullOrWhiteSpace(materialPath)) {

            return null;

        }

        Rendering.Material material = Assets.LoadMaterial(materialPath);
        foreach (string texturePath in material.Textures.Values) {

            Assets.LoadTextureAsync(texturePath);

        }

        return material;

    }
    /// <summary>
    /// Materialが参照する全Textureの非同期準備が完了したか確認する。
    /// </summary>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    private bool AreMaterialTexturesLoaded(Rendering.Material? material) {

        if (material is null) {

            return true;

        }

        foreach (string texturePath in material.Textures.Values) {

            if (!Assets.IsTextureLoaded(texturePath)) {

                return false;

            }

        }

        return true;

    }
    /// <summary>
    /// MaterialのTextureの読み込みに失敗していれば例外にする。
    /// </summary>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    private void ThrowIfMaterialTextureLoadFailed(Rendering.Material? material) {

        if (material is null) {

            return;

        }

        foreach (string texturePath in material.Textures.Values) {

            Assets.ThrowIfTextureLoadFailed(texturePath);

        }

    }
    /// <summary>
    /// Materialが参照するTextureのLoad状態を診断表示へ追加する。
    /// </summary>
    /// <param name="states">解析または診断対象のState一覧</param>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    private void AppendMaterialTextureStates(List<string> states, Rendering.Material? material) {

        if (material is null) {

            return;

        }

        foreach (string texturePath in material.Textures.Values) {

            states.Add($"Texture[{texturePath}]={Assets.GetTextureLoadState(texturePath)}");

        }

    }

}
