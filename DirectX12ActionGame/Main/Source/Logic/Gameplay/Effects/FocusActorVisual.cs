using Seisei3DActionGame.Gameplay;
using System.Numerics;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 元のMaterialを保つ本体と、データで位置を選ぶ演出コピーを再利用する。
/// </summary>
internal sealed class FocusActorVisual : IDisposable {

    /// <summary>
    /// 元のTexture・Slot・合成方法を保つ本体コピーを保持する。
    /// </summary>
    private readonly ModelPoseSnapshot? _body;
    /// <summary>
    /// 粒状ノイズや輪郭を描くコピーを保持する。
    /// </summary>
    private readonly List<ModelPoseSnapshot> _overlays = [];
    /// <summary>
    /// 演出ごとの横ずれ量をPixel単位で保持する。
    /// </summary>
    private readonly float[] _offsets;
    /// <summary>
    /// Pixel距離のWorld換算に使うCameraを保持する。
    /// </summary>
    private readonly Camera? _camera;

    /// <summary>
    /// 検証済みBuilderの値を、このFocusActorVisualへ固定する。
    /// </summary>
    /// <param name="builder">必須項目を確認した構築設定</param>
    private FocusActorVisual(Builder builder) {

        ModelRenderer source = builder.Source;
        bool restoreBody = builder.RestoreBody;
        IReadOnlyList<string> retainedSlots = builder.RetainedSlots;
        float[] offsets = builder.Offsets;
        ScreenLayer overlayLayer = builder.OverlayLayer;
        Material material = builder.Material;
        _offsets = (float[])offsets.Clone();
        _camera = source.GameObject.Scene?.GetComponents<Camera>().FirstOrDefault();
        try {

            if (restoreBody) {

                // 元の合成を維持し、Bloomが必要なSlotはSceneの完成済み表示を残す。
                _body = source.CreateModelPoseSnapshot("TimeStopBody");
                _body.Passes.Main.SetScreenLayer(ScreenLayer.Overlay);
                _body.Passes.Main.SetHiddenSourceSlots(retainedSlots);

            }

            for (int index = 0; index < _offsets.Length; ++index) {

                ModelPoseSnapshot overlay = source.CreateModelPoseSnapshot("TimeStopAppearance");
                _overlays.Add(overlay);
                // SceneならParticleより前に合成し、手前の粒が後描画で覆われないようにする。
                overlay.Passes.Main.SetScreenLayer(overlayLayer);
                overlay.Passes.Main.Material = material;

            }

        }
        catch {

            Dispose();
            throw;

        }

    }

    /// <summary>
    /// 所有するすべてのコピーを解放する。
    /// </summary>
    public void Dispose() {

        foreach (ModelPoseSnapshot overlay in _overlays) {

            overlay.Dispose();

        }

        _overlays.Clear();
        _body?.Dispose();

    }

    /// <summary>
    /// 本体のPoseと各演出の画面上の横ずれを同期する。
    /// </summary>
    /// <param name="source">取得元</param>
    internal void CaptureFrom(ModelRenderer source) {

        _body?.CaptureFrom(source);
        Vector3 position = source.GameObject.Transform.GetPosition();
        Vector3 worldPerPixel = _camera?.ScreenHorizontalOffset(position, 1.0f) ?? Vector3.Zero;
        for (int index = 0; index < _overlays.Count; ++index) {

            Vector3 offset = worldPerPixel * _offsets[index];
            _overlays[index].CaptureFrom(source, offset);

        }

    }
    /// <summary>
    /// Resourceを維持したまま本体と演出を同時に切り替える。
    /// </summary>
    /// <param name="enabled">表示状態</param>
    internal void SetEnabled(bool enabled) {

        _body?.SetEnabled(enabled);
        foreach (ModelPoseSnapshot overlay in _overlays) {

            overlay.SetEnabled(enabled);

        }

    }

    /// <summary>
    /// FocusActorVisualの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 命中情報または描画Poseの取得元を保持する。
        /// </summary>
        private ModelRenderer? _source;
        /// <summary>
        /// RestoreBodyを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasRestoreBody;
        /// <summary>
        /// 元ModelでScene描画を残すMaterial Slot名を保持する。
        /// </summary>
        private IReadOnlyList<string>? _retainedSlots;
        /// <summary>
        /// 画面上でコピーを横へずらすPixel距離を保持する。
        /// </summary>
        private float[]? _offsets;
        /// <summary>
        /// 描画コピーを合成するRender Layerを保持する。
        /// </summary>
        private ScreenLayer? _overlayLayer;
        /// <summary>
        /// 描画に適用するMaterialを保持する。
        /// </summary>
        private Material? _material;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal ModelRenderer Source => BuilderValidation.Required(_source, nameof(Source));
        /// <summary>
        /// 元の面も描画コピーとして復元するかを保持する。
        /// </summary>
        internal bool RestoreBody { get; private set; }
        /// <summary>
        /// 元ModelでScene描画を残すMaterial Slot名を保持する。
        /// </summary>
        internal IReadOnlyList<string> RetainedSlots => BuilderValidation.Required(_retainedSlots, nameof(RetainedSlots));
        /// <summary>
        /// 画面上でコピーを横へずらすPixel距離を保持する。
        /// </summary>
        internal float[] Offsets => BuilderValidation.Required(_offsets, nameof(Offsets));
        /// <summary>
        /// 描画コピーを合成するRender Layerを保持する。
        /// </summary>
        internal ScreenLayer OverlayLayer => _overlayLayer ?? throw new InvalidOperationException("初期化前の表示層へアクセスした。");
        /// <summary>
        /// 描画コピーへ適用する共有Materialを保持する。
        /// </summary>
        internal Material Material => BuilderValidation.Required(_material, nameof(Material));

        /// <summary>
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name="value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithSource(ModelRenderer value) {

            _source = value;
            return this;

        }
        /// <summary>
        /// 元の面も描画コピーとして復元するかを指定する。
        /// </summary>
        /// <param name="value">元の面も描画コピーとして復元するか</param>
        /// <returns>このBuilder</returns>
        public Builder WithRestoreBody(bool value) {

            RestoreBody = value;
            _hasRestoreBody = true;
            return this;

        }
        /// <summary>
        /// 元ModelでScene描画を残すMaterial Slot名を指定する。
        /// </summary>
        /// <param name="value">元ModelでScene描画を残すMaterial Slot名</param>
        /// <returns>このBuilder</returns>
        public Builder WithRetainedSlots(IReadOnlyList<string> value) {

            _retainedSlots = value;
            return this;

        }
        /// <summary>
        /// 画面上でコピーを横へずらすPixel距離を指定する。
        /// </summary>
        /// <param name="value">画面上でコピーを横へずらすPixel距離</param>
        /// <returns>このBuilder</returns>
        public Builder WithOffsets(float[] value) {

            _offsets = value;
            return this;

        }
        /// <summary>
        /// 描画コピーを合成するRender Layerを指定する。
        /// </summary>
        /// <param name="value">描画コピーを合成するRender Layer</param>
        /// <returns>このBuilder</returns>
        public Builder WithOverlayLayer(ScreenLayer value) {

            _overlayLayer = value;
            return this;

        }
        /// <summary>
        /// 描画コピーへ適用する共有Materialを指定する。
        /// </summary>
        /// <param name="value">描画コピーへ適用する共有Material</param>
        /// <returns>このBuilder</returns>
        public Builder WithMaterial(Material value) {

            _material = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのFocusActorVisual</returns>
        public FocusActorVisual Build() {

            List<string> missing = [];
            if (_source is null) {

                missing.Add(nameof(Source));

            }

            if (!_hasRestoreBody) {

                missing.Add(nameof(RestoreBody));

            }

            if (_retainedSlots is null) {

                missing.Add(nameof(RetainedSlots));

            }

            if (_offsets is null) {

                missing.Add(nameof(Offsets));

            }

            if (_overlayLayer is null) {

                missing.Add(nameof(OverlayLayer));

            }

            if (_material is null) {

                missing.Add(nameof(Material));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("FocusActorVisual.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new FocusActorVisual(this);

        }

    }

}
