using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ModelRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
public abstract class ModelRenderer : Component
{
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
    /// Native Modelを保持する。
    /// </summary>
    private NativeModel? _nativeModel;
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
    /// Uses Skinningを取得する。
    /// </summary>
    protected virtual bool UsesSkinning => false;
    /// <summary>
    /// Uses Morph Targetsを取得する。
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
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidDataException($"{GetType().Name} needs a model asset path.");
        }

        Assets.LoadModelAsync(model, UsesSkinning, UsesMorphTargets);

        // Material JSON自体は小さいためここで解析し、参照Textureだけを非同期Decodeへ送る。
        _legacyMaterial = ResolveMaterial(material);
        _resolvedMaterials.Clear();
        for (
            /// <summary>
            /// slotIndexを保持する。
            /// </summary>
            int slotIndex = 0; slotIndex < materials.Count; ++slotIndex)
        {
            _resolvedMaterials.Add(ResolveMaterial(materials[slotIndex]));
        }
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds)
    {
        if (_nativeModel is not null)
        {
            ApplyPendingRuntimeMaterials();
            return;
        }

        Assets.ThrowIfModelLoadFailed(model, UsesSkinning, UsesMorphTargets);
        ThrowIfMaterialTextureLoadFailed(_legacyMaterial);
        for (
            /// <summary>
            /// slotIndexを保持する。
            /// </summary>
            int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex)
        {
            ThrowIfMaterialTextureLoadFailed(_resolvedMaterials[slotIndex]);
        }
        if (!Assets.IsModelLoaded(model, UsesSkinning, UsesMorphTargets) ||
            !AreMaterialTexturesLoaded(_legacyMaterial) ||
            _resolvedMaterials.Any(material => !AreMaterialTexturesLoaded(material)))
        {
            return;
        }

        // Assimp/WICのCPU処理が終わった後に、GPU ResourceだけをMain Threadで確定する。
        _nativeModel = Core.CreateModel(
            model,
            GameObject.Name,
            GameObject.Transform,
            InitialAnimation,
            instancing,
            UsesSkinning,
            UsesMorphTargets,
            UsesSway);

        // 旧SchemaのMaterial PropertyはMaterial Slot 0として扱う。
        if (_legacyMaterial is not null)
        {
            _nativeModel.SetMaterial(0, _legacyMaterial.Bind(Core));
        }
        for (
            /// <summary>
            /// slotIndexを保持する。
            /// </summary>
            int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex)
        {
            /// <summary>
            /// materialを保持する。
            /// </summary>
            Rendering.Material? material = _resolvedMaterials[slotIndex];
            if (material is not null)
            {
                _nativeModel.SetMaterial(slotIndex, material.Bind(Core));
            }
        }
        foreach ((
            /// <summary>
            /// materialSlotを保持する。
            /// </summary>
            int materialSlot,
            /// <summary>
            /// materialを保持する。
            /// </summary>
            Rendering.Material? material) in _runtimeMaterialOverrides)
        {
            if (material is null)
            {
                _nativeModel.ResetMaterial(materialSlot);
                _pendingRuntimeMaterialSlots.Remove(materialSlot);
            }
            else if (AreMaterialTexturesLoaded(material))
            {
                _nativeModel.SetMaterial(materialSlot, material.Bind(Core));
                _pendingRuntimeMaterialSlots.Remove(materialSlot);
            }
        }
        _nativeModel.SetEnabled(IsEffectivelyActive);
    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render()
    {
        _nativeModel?.SetTransform(GameObject.Transform);
    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy()
    {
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
    public Rendering.Material? GetMaterial(int materialSlot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialSlot);
        if (_runtimeMaterialOverrides.TryGetValue(materialSlot, out Rendering.Material? runtimeMaterial))
        {
            return runtimeMaterial;
        }
        if (materialSlot < _resolvedMaterials.Count && _resolvedMaterials[materialSlot] is not null)
        {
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
    public void SetMaterial(int materialSlot, Rendering.Material material)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialSlot);
        ArgumentNullException.ThrowIfNull(material);
        foreach (
            /// <summary>
            /// texturePathを保持する。
            /// </summary>
            string texturePath in material.Textures.Values)
        {
            Assets.LoadTextureAsync(texturePath);
        }
        _runtimeMaterialOverrides[materialSlot] = material;
        _pendingRuntimeMaterialSlots.Add(materialSlot);
        if (_nativeModel is not null && AreMaterialTexturesLoaded(material))
        {
            _nativeModel.SetMaterial(materialSlot, material.Bind(Core));
            _pendingRuntimeMaterialSlots.Remove(materialSlot);
        }
    }

    /// <summary>
    /// 指定Model SlotのRuntime/Scene Material差し替えを解除し、Model Asset既定Materialへ戻す。
    /// </summary>
    /// <param name="materialSlot">0始まりのModel Material Slot</param>
    public void ResetMaterial(int materialSlot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialSlot);
        _runtimeMaterialOverrides[materialSlot] = null;
        _pendingRuntimeMaterialSlots.Remove(materialSlot);
        _nativeModel?.ResetMaterial(materialSlot);
    }

    /// <summary>
    /// GameObject.ActiveまたはEnabled変更をNative Modelの描画参加状態へ即時反映する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active)
    {
        _nativeModel?.SetEnabled(active);
    }

    /// <summary>
    /// 利用可能なNative Modelを取得し、未生成または無効な状態なら例外にする。
    /// </summary>
    /// <returns>取得したNativeModelを返す。</returns>
    private protected NativeModel RequireNativeModel() => _nativeModel
        ?? throw new InvalidOperationException($"{GetType().Name} Native Model is still loading or has not started.");

    /// <summary>
    /// Load Debug Statusを取得する。
    /// </summary>
    internal string GetLoadDebugStatus()
    {
        /// <summary>
        /// statesを保持する。
        /// </summary>
        List<string> states =
        [
            $"Model={Assets.GetModelLoadState(model, UsesSkinning, UsesMorphTargets)}"
        ];
        AppendMaterialTextureStates(states, _legacyMaterial);
        for (
            /// <summary>
            /// slotIndexを保持する。
            /// </summary>
            int slotIndex = 0; slotIndex < _resolvedMaterials.Count; ++slotIndex)
        {
            AppendMaterialTextureStates(states, _resolvedMaterials[slotIndex]);
        }
        return string.Join(", ", states);
    }

    /// <summary>
    /// Runtimeで指定されたMaterialのTexture準備完了後、Native Slotへ差し替えを反映する。
    /// </summary>
    private void ApplyPendingRuntimeMaterials()
    {
        foreach (
            /// <summary>
            /// materialSlotを保持する。
            /// </summary>
            int materialSlot in _pendingRuntimeMaterialSlots.ToArray())
        {
            /// <summary>
            /// materialを保持する。
            /// </summary>
            Rendering.Material? material = _runtimeMaterialOverrides[materialSlot];
            if (material is null)
            {
                _pendingRuntimeMaterialSlots.Remove(materialSlot);
                continue;
            }
            ThrowIfMaterialTextureLoadFailed(material);
            if (AreMaterialTexturesLoaded(material))
            {
                _nativeModel!.SetMaterial(materialSlot, material.Bind(Core));
                _pendingRuntimeMaterialSlots.Remove(materialSlot);
            }
        }
    }

    /// <summary>
    /// Materialを解決する。
    /// </summary>
    /// <param name="materialPath">materialのLogical PathまたはFile Path</param>
    private Rendering.Material? ResolveMaterial(string? materialPath)
    {
        if (string.IsNullOrWhiteSpace(materialPath))
        {
            return null;
        }

        /// <summary>
        /// materialを保持する。
        /// </summary>
        Rendering.Material material = Assets.LoadMaterial(materialPath);
        foreach (
            /// <summary>
            /// texturePathを保持する。
            /// </summary>
            string texturePath in material.Textures.Values)
        {
            Assets.LoadTextureAsync(texturePath);
        }
        return material;
    }
    /// <summary>
    /// Materialが参照する全Textureの非同期準備が完了したか確認する。
    /// </summary>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    private bool AreMaterialTexturesLoaded(Rendering.Material? material)
    {
        if (material is null)
        {
            return true;
        }
        foreach (
            /// <summary>
            /// texturePathを保持する。
            /// </summary>
            string texturePath in material.Textures.Values)
        {
            if (!Assets.IsTextureLoaded(texturePath))
            {
                return false;
            }
        }
        return true;
    }
    /// <summary>
    /// Material Texture Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    private void ThrowIfMaterialTextureLoadFailed(Rendering.Material? material)
    {
        if (material is null)
        {
            return;
        }
        foreach (
            /// <summary>
            /// texturePathを保持する。
            /// </summary>
            string texturePath in material.Textures.Values)
        {
            Assets.ThrowIfTextureLoadFailed(texturePath);
        }
    }
    /// <summary>
    /// Materialが参照するTextureのLoad状態を診断表示へ追加する。
    /// </summary>
    /// <param name="states">解析または診断対象のState一覧</param>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    private void AppendMaterialTextureStates(
        List<string> states,
        Rendering.Material? material)
    {
        if (material is null)
        {
            return;
        }
        foreach (
            /// <summary>
            /// texturePathを保持する。
            /// </summary>
            string texturePath in material.Textures.Values)
        {
            states.Add($"Texture[{texturePath}]={Assets.GetTextureLoadState(texturePath)}");
        }
    }
}
