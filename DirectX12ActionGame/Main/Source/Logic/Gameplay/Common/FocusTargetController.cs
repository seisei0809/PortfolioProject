using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 狭い対象契約とデータで同じPoseを後描画し、元Modelの影とScene Depthを残す。
/// </summary>
internal sealed class FocusTargetController : IDisposable {

    /// <summary>
    /// 登録済みActorの取得元を保持する。
    /// </summary>
    private readonly Func<IEnumerable<IFocusTarget>> _targets;
    /// <summary>
    /// フォーカスの中心Actorを保持する。
    /// </summary>
    private readonly IFocusTarget _owner;
    /// <summary>
    /// Lock-on対象の取得元を保持する。
    /// </summary>
    private readonly Func<IFocusTarget?> _locked;
    /// <summary>
    /// 有効期間を問い合わせる述語を保持する。
    /// </summary>
    private readonly Func<bool> _isActive;
    /// <summary>
    /// 選別設定を保持する。
    /// </summary>
    private readonly FocusSettings _settings;
    /// <summary>
    /// 再利用する色保護用の描画コピーを保持する。
    /// </summary>
    private readonly Dictionary<ModelRenderer, FocusActorVisual> _snapshots = [];
    /// <summary>
    /// 役割別の共有Materialを保持する。
    /// </summary>
    private readonly IReadOnlyDictionary<string, Material> _materials;
    /// <summary>
    /// ノイズと輪郭の実経過秒を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 現Frameで必要なRendererを再利用する。
    /// </summary>
    private readonly HashSet<ModelRenderer> _selected = [];

    /// <summary>
    /// 検証済みBuilderの値を、このFocusTargetControllerへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private FocusTargetController(Builder builder) {

        Func<IEnumerable<IFocusTarget>> targets = builder.Targets;
        IFocusTarget owner = builder.Owner;
        Func<IFocusTarget?> locked = builder.Locked;
        Func<bool> isActive = builder.IsActive;
        FocusSettings settings = builder.Settings;
        IReadOnlyDictionary<string, Material> materials = builder.Materials;
        _targets = targets;
        _owner = owner;
        _locked = locked;
        _isActive = isActive;
        _settings = settings;
        _materials = materials;
        foreach (Material material in materials.Values) {

            FocusMaterialValidation.Validate(material);

        }

    }

    /// <summary>
    /// 所有する色保護の描画コピーを解放する。
    /// </summary>
    public void Dispose() {

        foreach (FocusActorVisual snapshot in _snapshots.Values) {

            snapshot.Dispose();

        }

        _snapshots.Clear();

    }

    /// <summary>
    /// 登録Actorの表示コピーを効果の成立前に作る。
    /// </summary>
    /// <returns>必要なRendererとコピーが準備済みか</returns>
    internal bool TryPrepare() {

        bool ready = true;
        foreach (IFocusTarget target in _targets()) {

            if (!ReferenceEquals(target, _owner) && target.Team == _owner.Team) {

                continue;

            }

            string role = ReferenceEquals(target, _owner) ? _settings.OwnerAppearance : _settings.OpponentAppearance;
            FocusAppearanceSettings appearance = _settings.Appearances[role];
            if (!appearance.RestoreBody && appearance.OverlayOffsetsPixels.Length == 0) {

                continue;

            }

            if (target.FocusRenderer is not ModelRenderer renderer) {

                continue;

            }

            if (!renderer.IsReady) {

                ready = false;
                continue;

            }

            if (_snapshots.ContainsKey(renderer)) {

                continue;

            }

            FocusActorVisual snapshot = new FocusActorVisual.Builder().WithSource(renderer).WithRestoreBody(appearance.RestoreBody).WithRetainedSlots(appearance.RetainedSceneSlots).WithOffsets(appearance.OverlayOffsetsPixels).WithOverlayLayer(appearance.OverlayLayer).WithMaterial(_materials[role]).Build();
            snapshot.SetEnabled(false);
            _snapshots.Add(renderer, snapshot);
            ready = false;

        }

        return ready;

    }
    /// <summary>
    /// 再成立時にノイズと輪郭の時計を揃える。
    /// </summary>
    internal void Begin() {

        _elapsed = 0;

    }
    /// <summary>
    /// 実時間で表示係数を進める。
    /// </summary>
    /// <param name = "deltaSeconds">実Frame秒</param>
    internal void Update(float deltaSeconds) {

        TryPrepare();
        if (_isActive()) {

            _elapsed += deltaSeconds;

        }

    }
    /// <summary>
    /// 描画直前にも有効期間と対象の変更を反映する。
    /// </summary>
    internal void Refresh() {

        if (!_isActive()) {

            Clear();
            return;

        }

        foreach (Material material in _materials.Values) {

            material.SetFloat(MaterialParameterNames.CustomFloat0, _elapsed);

        }

        _selected.Clear();
        IFocusTarget? locked = _locked();
        foreach (IFocusTarget target in _targets()) {

            bool wanted = ReferenceEquals(target,
                _owner) ? _settings.IncludeOwner : target.Team != _owner.Team && ((_settings.IncludeLockedTarget && ReferenceEquals(target,
                locked)) || Vector3.Distance(target.Position, _owner.Position) <= _settings.EnemyRadius);
            if (!target.CanFocus || !wanted || target.FocusRenderer is not ModelRenderer renderer || !renderer.IsReady || !renderer.Enabled || !renderer.GameObject.Active) {

                continue;

            }

            _selected.Add(renderer);
            if (!_snapshots.TryGetValue(renderer, out FocusActorVisual? snapshot)) {

                continue;

            }

            snapshot.CaptureFrom(renderer);
            snapshot.SetEnabled(true);

        }

        foreach ((ModelRenderer renderer, FocusActorVisual snapshot) in _snapshots.ToArray()) {

            if (!_selected.Contains(renderer)) {

                snapshot.SetEnabled(false);
                if (renderer.GameObject.Scene is null) {

                    snapshot.Dispose();
                    _snapshots.Remove(renderer);

                }

            }

        }

    }
    /// <summary>
    /// 色保護用の描画コピーをすべて非表示にする。
    /// </summary>
    internal void Clear() {

        foreach (FocusActorVisual snapshot in _snapshots.Values) {

            snapshot.SetEnabled(false);

        }

        _selected.Clear();
        _elapsed = 0;

    }

    /// <summary>
    /// FocusTargetControllerの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Sceneに登録済みの戦闘対象の取得口を保持する。
        /// </summary>
        private Func<IEnumerable<IFocusTarget>>? _targets;
        /// <summary>
        /// 焦点を持つ所有者（IFocusTarget）を保持する。
        /// </summary>
        private IFocusTarget? _owner;
        /// <summary>
        /// 現在Lock-onしている対象の取得口を保持する。
        /// </summary>
        private Func<IFocusTarget?>? _locked;
        /// <summary>
        /// 構築に必要なIsActiveを保持する。
        /// </summary>
        private Func<bool>? _isActive;
        /// <summary>
        /// 読み込み時に検証した行動または描画の設定を保持する。
        /// </summary>
        private FocusSettings? _settings;
        /// <summary>
        /// 役割ID別の共有Materialを保持する。
        /// </summary>
        private IReadOnlyDictionary<string, Material>? _materials;

        /// <summary>
        /// Sceneに登録済みの戦闘対象の取得口を保持する。
        /// </summary>
        internal Func<IEnumerable<IFocusTarget>> Targets => BuilderValidation.Required(_targets, nameof(Targets));
        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal IFocusTarget Owner => BuilderValidation.Required(_owner, nameof(Owner));
        /// <summary>
        /// 現在Lock-onしている対象の取得口を保持する。
        /// </summary>
        internal Func<IFocusTarget?> Locked => BuilderValidation.Required(_locked, nameof(Locked));
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を保持する。
        /// </summary>
        internal Func<bool> IsActive => BuilderValidation.Required(_isActive, nameof(IsActive));
        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal FocusSettings Settings => BuilderValidation.Required(_settings, nameof(Settings));
        /// <summary>
        /// 役割ID別の共有Materialを保持する。
        /// </summary>
        internal IReadOnlyDictionary<string, Material> Materials => BuilderValidation.Required(_materials, nameof(Materials));

        /// <summary>
        /// Sceneに登録済みの戦闘対象の取得口を指定する。
        /// </summary>
        /// <param name = "value">Sceneに登録済みの戦闘対象の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithTargets(Func<IEnumerable<IFocusTarget>> value) {

            _targets = value;
            return this;

        }
        /// <summary>
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name = "value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithOwner(IFocusTarget value) {

            _owner = value;
            return this;

        }
        /// <summary>
        /// 現在Lock-onしている対象の取得口を指定する。
        /// </summary>
        /// <param name = "value">現在Lock-onしている対象の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithLocked(Func<IFocusTarget?> value) {

            _locked = value;
            return this;

        }
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を指定する。
        /// </summary>
        /// <param name = "value">表示期間と所有者の有効状態を判定する述語</param>
        /// <returns>このBuilder</returns>
        public Builder WithIsActive(Func<bool> value) {

            _isActive = value;
            return this;

        }
        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(FocusSettings value) {

            _settings = value;
            return this;

        }
        /// <summary>
        /// 役割ID別の共有Materialを指定する。
        /// </summary>
        /// <param name = "value">役割ID別の共有Material</param>
        /// <returns>このBuilder</returns>
        public Builder WithMaterials(IReadOnlyDictionary<string, Material> value) {

            _materials = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのFocusTargetController</returns>
        public FocusTargetController Build() {

            List<string> missing = [];
            if (_targets is null) {

                missing.Add(nameof(Targets));

            }

            if (_owner is null) {

                missing.Add(nameof(Owner));

            }

            if (_locked is null) {

                missing.Add(nameof(Locked));

            }

            if (_isActive is null) {

                missing.Add(nameof(IsActive));

            }

            if (_settings is null) {

                missing.Add(nameof(Settings));

            }

            if (_materials is null) {

                missing.Add(nameof(Materials));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("FocusTargetController.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new FocusTargetController(this);

        }

    }

}
