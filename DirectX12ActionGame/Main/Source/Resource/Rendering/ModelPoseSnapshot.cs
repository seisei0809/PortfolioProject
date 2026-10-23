using Seisei3DActionGame.Framework;
using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ModelをSceneまたは画面効果後に描く層を定義する。
/// </summary>
public enum ModelRenderLayer {

    Scene = 0,
    AfterPostProcess = 1

}

/// <summary>
/// Sway・物理なしのModel Instanceを所有し、取得した表示Poseを固定して描画する。
/// </summary>
public sealed class ModelPoseSnapshot : IDisposable {

    /// <summary>
    /// 所有する固定Pose用Native Modelを保持する。
    /// </summary>
    private readonly NativeModel _model;
    /// <summary>
    /// MaterialをBindする所有Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// Bone・Morphの複写を必要とするSkinned Modelかを保持する。
    /// </summary>
    private readonly bool _usesSkinning;
    /// <summary>
    /// 取得元と照合するModel Asset Pathを保持する。
    /// </summary>
    private readonly string _assetPath;
    /// <summary>
    /// Offset描画用のTransform配列を再利用する。
    /// </summary>
    private readonly Transform _offsetTransform = new();

    /// <summary>
    /// 検証済みBuilderの値を、このModelPoseSnapshotへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private ModelPoseSnapshot(Builder builder) {

        NativeModel model = builder.Model;
        CoreRuntime core = builder.Core;
        bool usesSkinning = builder.UsesSkinning;
        string assetPath = builder.AssetPath;
        _model = model;
        _core = core;
        _usesSkinning = usesSkinning;
        _assetPath = assetPath;

    }

    /// <summary>
    /// 表示中の位置・回転・Scaleと、Animation・Morph・Sway込みのPoseを固定する。
    /// </summary>
    /// <param name = "source">同じAssetを使用する表示中のModel</param>
    public void CaptureFrom(ModelRenderer source) => CaptureFrom(source, Vector3.Zero);
    /// <summary>
    /// 表示Poseを固定し、取得先だけをWorld Offsetで移動する。
    /// </summary>
    /// <param name = "source">同じAssetの取得元</param>
    /// <param name = "offset">描画用のWorldずれ量</param>
    public void CaptureFrom(ModelRenderer source, Vector3 offset) {

        ArgumentNullException.ThrowIfNull(source);
        if (!string.Equals(source.PoseAssetPath, _assetPath, StringComparison.OrdinalIgnoreCase)) {

            throw new ArgumentException("Snapshot requires the same Model Asset.", nameof(source));

        }

        source.SyncTransformToNative();
        if (_usesSkinning) {

            _model.CopyPoseFrom(source.PoseSource);

        }

        for (int axis = 0; axis < 3; ++axis) {

            _offsetTransform.Position[axis] = source.GameObject.Transform.Position[axis] + offset[axis];
            _offsetTransform.Rotation[axis] = source.GameObject.Transform.Rotation[axis];
            _offsetTransform.Scale[axis] = source.GameObject.Transform.Scale[axis];

        }

        _model.SetTransform(_offsetTransform);

    }
    /// <summary>
    /// 固定Instanceだけの色・Alpha・合成を設定する。
    /// </summary>
    /// <param name = "tint">RGB倍率とAlpha倍率</param>
    /// <param name = "blendMode">残像の合成方法</param>
    public void SetTintOverride(Vector4 tint, MaterialBlendMode blendMode) => _model.SetTintOverride(tint, blendMode);
    /// <summary>
    /// Resourceを維持したまま表示・非表示を切り替える。
    /// </summary>
    /// <param name = "enabled">表示する場合はtrue</param>
    public void SetEnabled(bool enabled) => _model.SetEnabled(enabled);
    /// <summary>
    /// 固定Instanceの全Slotを同じMaterialで描く。nullで解除する。
    /// </summary>
    /// <param name = "material">使用する共有Material</param>
    public void SetMaterialForAllSlots(Material? material) {

        material?.PrepareForModel(_core, _usesSkinning);
        _model.SetMaterialForAllSlots(material?.Bind(_core));

    }
    /// <summary>
    /// 固定Instanceの描画層を設定する。
    /// </summary>
    /// <param name = "renderLayer">Sceneまたは画面効果後</param>
    public void SetRenderLayer(ModelRenderLayer renderLayer) => _model.SetRenderLayer(renderLayer);
    /// <summary>
    /// 元Slot名で、このInstanceの描画だけを除外する。空配列で解除する。
    /// </summary>
    /// <param name = "slots">非表示にする元Slot名</param>
    public void SetHiddenSourceSlots(IReadOnlyList<string> slots) {

        ArgumentNullException.ThrowIfNull(slots);
        if (slots.Any(slot => string.IsNullOrWhiteSpace(slot) || slot.Contains('\0'))) {

            throw new ArgumentException("Hidden source slots need nonempty names without NUL.", nameof(slots));

        }

        _model.SetHiddenSourceSlots(slots);

    }
    /// <summary>
    /// 所有するModel Instanceを解放する。
    /// </summary>
    public void Dispose() => _model.Dispose();

    /// <summary>
    /// ModelPoseSnapshotの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    internal sealed class Builder {

        /// <summary>
        /// Poseの取得先となるNative Modelを保持する。
        /// </summary>
        private NativeModel? _model;
        /// <summary>
        /// Native機能の呼び出しを管理するCoreRuntimeを保持する。
        /// </summary>
        private CoreRuntime? _core;
        /// <summary>
        /// UsesSkinningを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasUsesSkinning;
        /// <summary>
        /// ModelまたはFontのPack内Pathを保持する。
        /// </summary>
        private string? _assetPath;

        /// <summary>
        /// Poseの取得先となるNative Modelを保持する。
        /// </summary>
        internal NativeModel Model => BuilderValidation.Required(_model, nameof(Model));
        /// <summary>
        /// Native Resourceを確定するCore Runtimeを保持する。
        /// </summary>
        internal CoreRuntime Core => BuilderValidation.Required(_core, nameof(Core));
        /// <summary>
        /// 骨行列を持つ描画コピーかを保持する。
        /// </summary>
        internal bool UsesSkinning { get; private set; }
        /// <summary>
        /// ModelまたはFontのPack内Pathを保持する。
        /// </summary>
        internal string AssetPath => BuilderValidation.Required(_assetPath, nameof(AssetPath));

        /// <summary>
        /// Poseの取得先となるNative Modelを指定する。
        /// </summary>
        /// <param name = "value">Poseの取得先となるNative Model</param>
        /// <returns>このBuilder</returns>
        public Builder WithModel(NativeModel value) {

            _model = value;
            return this;

        }
        /// <summary>
        /// Native Resourceを確定するCore Runtimeを指定する。
        /// </summary>
        /// <param name = "value">Native Resourceを確定するCore Runtime</param>
        /// <returns>このBuilder</returns>
        public Builder WithCore(CoreRuntime value) {

            _core = value;
            return this;

        }
        /// <summary>
        /// 骨行列を持つ描画コピーかを指定する。
        /// </summary>
        /// <param name = "value">骨行列を持つ描画コピーか</param>
        /// <returns>このBuilder</returns>
        public Builder WithUsesSkinning(bool value) {

            UsesSkinning = value;
            _hasUsesSkinning = true;
            return this;

        }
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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのModelPoseSnapshot</returns>
        public ModelPoseSnapshot Build() {

            List<string> missing = [];
            if (_model is null) {

                missing.Add(nameof(Model));

            }

            if (_core is null) {

                missing.Add(nameof(Core));

            }

            if (!_hasUsesSkinning) {

                missing.Add(nameof(UsesSkinning));

            }

            if (_assetPath is null) {

                missing.Add(nameof(AssetPath));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("ModelPoseSnapshot.Builder missing: " + string.Join(", ", missing));

            }

            return new ModelPoseSnapshot(this);

        }

    }

}
