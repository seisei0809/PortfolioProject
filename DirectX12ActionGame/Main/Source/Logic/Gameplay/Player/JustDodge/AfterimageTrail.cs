using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のウィッチタイム（世界演出）が有効な間だけ表示PoseをPoolへ固定し、効果中は実時間でFadeし、効果終了で全残像を消す。
/// </summary>
internal sealed class AfterimageTrail : IDisposable {

    /// <summary>
    /// Poseを取得する表示中のPlayerを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _source;
    /// <summary>
    /// Profileの残像設定を保持する。
    /// </summary>
    private readonly PlayerAfterimageSettings _settings;
    /// <summary>
    /// 使い回す固定PoseのModel Instanceを保持する。
    /// </summary>
    private ModelPoseSnapshot[] _pool = [];
    /// <summary>
    /// 各残像の実時間の年齢を保持する。
    /// </summary>
    private readonly float[] _ages;
    /// <summary>
    /// 現在Captureを許可しているかを保持する。
    /// </summary>
    private bool _capturing;
    /// <summary>
    /// ジャスト回避成立からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 次のCaptureの実時間を保持する。
    /// </summary>
    private float _nextCapture;
    /// <summary>
    /// 次に再利用するPoolのIndexを保持する。
    /// </summary>
    private int _slot;
    /// <summary>
    /// Profileから一度設定した専用共有Materialを保持する。
    /// </summary>
    private readonly Material _material;
    /// <summary>
    /// 有効期間を外部から問い合わせる条件を保持する。
    /// </summary>
    private readonly Func<bool> _isActive;
    /// <summary>
    /// 待機Poseの重なりを避けるための取得条件を保持する。
    /// </summary>
    private readonly Func<bool> _canCapture;

    /// <summary>
    /// 検証済みBuilderの値を、このAfterimageTrailへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private AfterimageTrail(Builder builder) {

        RiggedModelRenderer source = builder.Source;
        PlayerAfterimageSettings settings = builder.Settings;
        Func<bool> isActive = builder.IsActive;
        Material material = builder.Material;
        Func<bool> canCapture = builder.CanCapture;
        _source = source;
        _settings = settings;
        _isActive = isActive;
        _canCapture = canCapture;
        _ages = new float[_settings.MaximumCount];
        Array.Fill(_ages, _settings.FadeSeconds);
        _material = material;
        _material.SetVector4(MaterialParameterNames.DiffuseColor, new Vector4(_settings.NeonColor[0],
            _settings.NeonColor[1], _settings.NeonColor[2], _settings.BodyOpacity));
        _material.SetVector4(MaterialParameterNames.CustomVector0, new Vector4(_settings.RimStrength,
            _settings.RimPower, _settings.FadeSeconds, _settings.BodyOpacity));
        _material.SetVector4(MaterialParameterNames.CustomVector1, new Vector4(_settings.StripeSpacingPixels,
            _settings.StripeSpeedPixelsPerSecond, 0, 0));
        _material.SetBlendMode(_settings.BlendMode);

    }

    /// <summary>
    /// Poolが所有する固定Instanceを解放する。
    /// </summary>
    public void Dispose() {

        foreach (ModelPoseSnapshot snapshot in _pool) {

            snapshot?.Dispose();

        }

        _pool = [];

    }

    /// <summary>
    /// ジャスト回避の成立でCaptureを許可する。 実際のCaptureはウィッチタイムが有効な間だけ行い、再成立すると取得時刻を更新する。
    /// </summary>
    internal void Begin() {

        _capturing = true;
        _elapsed = 0.0f;
        _nextCapture = 0.0f;

    }
    /// <summary>
    /// 新しいCaptureを止める。全表示の解除はClearで行う。
    /// </summary>
    internal void End() => _capturing = false;
    /// <summary>
    /// 操作開始前に残像InstanceとSkinning描画のPSOを用意する。
    /// </summary>
    /// <returns>Core更新を終えたPoolがあるか</returns>
    internal bool TryPrepare() {

        if (!_source.IsReady) {

            return false;

        }

        if (_pool.Length == 0) {

            _pool = new ModelPoseSnapshot[_settings.MaximumCount];
            for (int index = 0; index < _pool.Length; ++index) {

                _pool[index] = _source.CreatePoseSnapshot($"JustDodgeAfterimage{index}");
                _pool[index].SetRenderLayer(ModelRenderLayer.AfterPostProcess);
                _pool[index].SetMaterialForAllSlots(_material);
                _pool[index].SetTintOverride(new Vector4(1, 1, 1, 0), _settings.BlendMode);

            }

            return false;

        }

        return true;

    }
    /// <summary>
    /// Poolを一度だけ用意し、残像の寿命とCapture間隔を実時間で進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Update(float deltaSeconds) {

        if (!TryPrepare()) {

            return;

        }

        // Layerまたは画面演出が終わったFrameで全表示を解除し、終了後のFadeを残さない。
        if (!_isActive()) {

            Clear();
            return;

        }

        if (_capturing) {

            _elapsed += deltaSeconds;

        }

        for (int index = 0; index < _pool.Length; ++index) {

            if (_ages[index] >= _settings.FadeSeconds) {

                continue;

            }

            _ages[index] += deltaSeconds;
            float alpha = MathF.Max(0.0f, 1.0f - _ages[index] / _settings.FadeSeconds);
            _pool[index].SetTintOverride(new Vector4(1, 1, 1, alpha), _settings.BlendMode);
            if (alpha <= 0.0f) {

                _pool[index].SetEnabled(false);

            }

        }

    }
    /// <summary>
    /// 物理・Grounding・Camera更新後の実際の表示Poseを間隔ごとに固定する。
    /// </summary>
    internal void Render() {

        // 他ComponentのUpdateで終了した場合も、描画前に残像をすべて消す。
        if (!_isActive()) {

            Clear();
            return;

        }

        if (!_capturing || !_canCapture() || _pool.Length == 0 || _elapsed < _nextCapture) {

            return;

        }

        // 遅いFrameで同じPoseを複数並べず、過ぎたCapture時刻は飛ばす。
        // Poolを一周したら古い残像を置き換え、ウィッチタイムの最後まで取得を続ける。
        _nextCapture = (MathF.Floor(_elapsed / _settings.IntervalSeconds) + 1.0f) * _settings.IntervalSeconds;
        _pool[_slot].CaptureFrom(_source);
        _pool[_slot].SetTintOverride(Vector4.One, _settings.BlendMode);
        _pool[_slot].SetEnabled(true);
        _ages[_slot] = 0.0f;
        _slot = (_slot + 1) % _pool.Length;

    }
    /// <summary>
    /// 効果終了・再戦・死亡・無効化時にCaptureと表示を即解除する。Poolは維持する。
    /// </summary>
    internal void Clear() {

        // 停止済みのPoolへ毎Frame同じNative操作を繰り返さない。
        if (!_capturing && !_ages.Any(age => age < _settings.FadeSeconds)) {

            return;

        }

        End();
        Array.Fill(_ages, _settings.FadeSeconds);
        foreach (ModelPoseSnapshot snapshot in _pool) {

            snapshot.SetEnabled(false);

        }

    }

    /// <summary>
    /// AfterimageTrailの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 命中情報または描画Poseの取得元を保持する。
        /// </summary>
        private RiggedModelRenderer? _source;
        /// <summary>
        /// 読み込み時に検証した行動または描画の設定を保持する。
        /// </summary>
        private PlayerAfterimageSettings? _settings;
        /// <summary>
        /// 構築に必要なIsActiveを保持する。
        /// </summary>
        private Func<bool>? _isActive;
        /// <summary>
        /// 描画に適用するMaterialを保持する。
        /// </summary>
        private Material? _material;
        /// <summary>
        /// 構築に必要なCanCaptureを保持する。
        /// </summary>
        private Func<bool>? _canCapture;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal RiggedModelRenderer Source => BuilderValidation.Required(_source, nameof(Source));
        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal PlayerAfterimageSettings Settings => BuilderValidation.Required(_settings, nameof(Settings));
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を保持する。
        /// </summary>
        internal Func<bool> IsActive => BuilderValidation.Required(_isActive, nameof(IsActive));
        /// <summary>
        /// 描画コピーへ適用する共有Materialを保持する。
        /// </summary>
        internal Material Material => BuilderValidation.Required(_material, nameof(Material));
        /// <summary>
        /// CanCaptureとして使用する構築値を保持する。
        /// </summary>
        internal Func<bool> CanCapture => BuilderValidation.Required(_canCapture, nameof(CanCapture));

        /// <summary>
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name = "value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithSource(RiggedModelRenderer value) {

            _source = value;
            return this;

        }
        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(PlayerAfterimageSettings value) {

            _settings = value;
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
        /// 描画コピーへ適用する共有Materialを指定する。
        /// </summary>
        /// <param name = "value">描画コピーへ適用する共有Material</param>
        /// <returns>このBuilder</returns>
        public Builder WithMaterial(Material value) {

            _material = value;
            return this;

        }
        /// <summary>
        /// CanCaptureとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">CanCaptureとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithCanCapture(Func<bool> value) {

            _canCapture = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのAfterimageTrail</returns>
        public AfterimageTrail Build() {

            List<string> missing = [];
            if (_source is null) {

                missing.Add(nameof(Source));

            }

            if (_settings is null) {

                missing.Add(nameof(Settings));

            }

            if (_isActive is null) {

                missing.Add(nameof(IsActive));

            }

            if (_material is null) {

                missing.Add(nameof(Material));

            }

            if (_canCapture is null) {

                missing.Add(nameof(CanCapture));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("AfterimageTrail.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new AfterimageTrail(this);

        }

    }

}
