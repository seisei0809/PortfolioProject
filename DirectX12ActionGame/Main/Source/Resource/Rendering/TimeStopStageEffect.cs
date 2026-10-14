using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 設定・中心・有効期間を受け、床に沿う光の波紋を使い回して描画する。
/// </summary>
internal sealed class TimeStopStageEffect : IDisposable {

    /// <summary>
    /// 空間設定を保持する。
    /// </summary>
    private readonly TimeStopStageSettings _settings;
    /// <summary>
    /// 準備と生成に使うAssetManagerを保持する。
    /// </summary>
    private readonly AssetManager _assets;
    /// <summary>
    /// Native Resourceの所有Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 有効期間を問い合わせる述語を保持する。
    /// </summary>
    private readonly Func<bool> _isActive;
    /// <summary>
    /// 固有の波紋Materialを保持する。
    /// </summary>
    private readonly Material _material;
    /// <summary>
    /// 初回だけ生成する板Modelを保持する。
    /// </summary>
    private readonly List<NativeModel> _surfaces = [];
    /// <summary>
    /// 床のTransformを保持する。
    /// </summary>
    private readonly Transform[] _transforms = [new()];
    /// <summary>
    /// 成立位置を固定した空間の中心を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 実時間の経過秒を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 外部から渡された総継続秒を保持する。
    /// </summary>
    private float _duration;
    /// <summary>
    /// 再生要求が残っているかを保持する。
    /// </summary>
    private bool _playing;

    /// <summary>
    /// Poolを非表示にして所有するModelを解放する。
    /// </summary>
    public void Dispose() {

        Stop();
        foreach (NativeModel surface in _surfaces) {

            surface.Dispose();

        }

        _surfaces.Clear();

    }

    /// <summary>
    /// 非再生中も床Modelと描画PSOをロード中に確定する。
    /// </summary>
    /// <returns>Core更新後の表示Resourceがあるか</returns>
    internal bool TryPrepare() {

        // 準備失敗を黙って隠さず、生成は一度だけ行う。
        _assets.ThrowIfModelLoadFailed(logicalPath: _settings.Model, useSkinning: false, useMorphTargets: false);
        if (!_assets.IsModelLoaded(logicalPath: _settings.Model, useSkinning: false, useMorphTargets: false)) {

            return false;

        }

        if (_surfaces.Count == 0) {

            _material.PrepareForModel(_core, false);
            foreach (Transform transform in _transforms) {

                NativeModel surface = _core.CreateModel(new ModelCreation() { ConfigAssetPath = _settings.Model, InstanceName = "TimeStopField", Transform = transform, InitialAnimation = null, UseInstancing = false, UseSkinning = false, UseMorphTargets = false, UseSway = false });
                surface.SetEnabled(false);
                _surfaces.Add(surface);
                surface.SetMaterialForAllSlots(_material.Bind(_core));
                surface.SetRenderLayer(ModelRenderLayer.AfterPostProcess);

            }

            return false;

        }

        return true;

    }
    /// <summary>
    /// 中心と実継続秒を固定して再生を開始する。
    /// </summary>
    /// <param name = "center">開始時のWorld位置</param>
    /// <param name = "duration">外部の総実秒数</param>
    internal void Begin(Vector3 center, float duration) {

        if (!float.IsFinite(duration) || duration <= 0.0f || !float.IsFinite(center.X) || !float.IsFinite(center.Z)) {

            throw new ArgumentOutOfRangeException(nameof(duration));

        }

        _center = new Vector3(center.X, _settings.FloorHeight, center.Z);
        _elapsed = 0.0f;
        _duration = duration;
        _playing = true;
        float r = _settings.Radius;
        float t = _settings.SurfaceThickness;
        SetSurface(0, _center - Vector3.UnitY * t * 0.5f, new Vector3(r * 2, t, r * 2));
        Render();

    }
    /// <summary>
    /// 実時間だけで再生曲線を進める。
    /// </summary>
    /// <param name = "deltaSeconds">実経過秒</param>
    internal void Update(float deltaSeconds) {

        _elapsed += deltaSeconds;
        Render();

    }
    /// <summary>
    /// 描画直前に有効期間とMaterial時刻を同期する。
    /// </summary>
    internal void Render() {

        if (!_playing || !_isActive() || _elapsed >= _duration) {

            Stop();
            return;

        }

        if (!TryPrepare()) {

            return;

        }

        _material.SetVector4("CustomVector0", new Vector4(_center.X, _center.Y, _center.Z, _settings.Radius));
        _material.SetVector4("CustomVector1", new Vector4(_elapsed, _duration, MathF.Min(_settings.ExpandSeconds, _duration), MathF.Min(_settings.FadeSeconds, _duration)));
        for (int index = 0; index < _surfaces.Count; ++index) {

            _surfaces[index].SetTransform(_transforms[index]);
            _surfaces[index].SetEnabled(true);

        }

    }
    /// <summary>
    /// 突然の無効化・死亡・再戦では即座に非表示にする。
    /// </summary>
    internal void Stop() {

        _playing = false;
        foreach (NativeModel surface in _surfaces) {

            surface.SetEnabled(false);

        }

    }

    /// <summary>
    /// 検証済みBuilderの値を、このTimeStopStageEffectへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private TimeStopStageEffect(Builder builder) {

        TimeStopStageSettings settings = builder.Settings;
        AssetManager assets = builder.Assets;
        CoreRuntime core = builder.Core;
        Func<bool> isActive = builder.IsActive;
        settings.Validate("stage");
        _settings = settings;
        _assets = assets;
        _core = core;
        _isActive = isActive;
        _material = assets.LoadMaterial(settings.Material);
        ValidateMaterial();
        assets.LoadModelAsync(logicalPath: settings.Model, useSkinning: false, useMorphTargets: false);

    }
    /// <summary>
    /// 配置する板の寸法と位置を記録する。
    /// </summary>
    /// <param name = "index">板の番号</param>
    /// <param name = "position">中心位置</param>
    /// <param name = "scale">板の寸法</param>
    private void SetSurface(int index, Vector3 position, Vector3 scale) {

        _transforms[index].Position = [position.X, position.Y, position.Z];
        _transforms[index].Scale = [scale.X, scale.Y, scale.Z];

    }
    /// <summary>
    /// Shaderの必須パラメータと加算合成を検証する。
    /// </summary>
    private void ValidateMaterial() {

        if (_material.BlendMode != MaterialBlendMode.Additive) {

            throw new InvalidDataException("Stage Material must be Additive.");

        }

        foreach (string name in new[] {

            "Shininess",
            "ShadowThreshold",
            "ShadowSmoothness",
            "SpecularStrength"

        }

        ) {

            if (!_material.Parameters.TryGetValue(name, out float[]? value) || value.Length != 1 || !float.IsFinite(value[0]) || value[0] <= 0.0f) {

                throw new InvalidDataException($"Stage Material needs positive {name}.");

            }

        }

        foreach (string name in new[] {

            "DiffuseColor",
            "SpecularColor",
            "EmissiveColor",
            "AmbientColor"

        }

        ) {

            if (!_material.Parameters.TryGetValue(name, out float[]? value) || value.Length != 4 || value.Any(v => !float.IsFinite(v) || v < 0.0f)) {

                throw new InvalidDataException($"Invalid Stage Material color {name}.");

            }

        }

        if (_material.Parameters["AmbientColor"][1] <= 0) {

            throw new InvalidDataException("Stage Material requires positive outward ripple speed.");

        }

        if (!_material.Parameters.TryGetValue("ShadeColor", out float[]? shape) || shape.Length != 4 || shape.Any(v => !float.IsFinite(v)) || shape[0] < 0 || shape[1] >= shape[2] || shape[1] < -1 || shape[2] > 1 || shape[3] < 0 || shape[3] >= 1) {

            throw new InvalidDataException("Stage Material ShadeColor requires nonnegative warp, ordered arc thresholds in [-1,1], and falloff start in [0,1).");

        }

        if (_material.Parameters["DiffuseColor"][3] < 0 || _material.Parameters["DiffuseColor"][3] >= 1 || _material.Parameters["SpecularColor"][3] <= 0) {

            throw new InvalidDataException("Stage Material requires entrance inner ratio in [0,1) and positive halo width.");

        }

    }

    /// <summary>
    /// TimeStopStageEffectの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 読み込み時に検証した行動または描画の設定を保持する。
        /// </summary>
        private TimeStopStageSettings? _settings;
        /// <summary>
        /// Pack内のAssetと描画Resourceの取得口を保持する。
        /// </summary>
        private AssetManager? _assets;
        /// <summary>
        /// Native機能の呼び出しを管理するCoreRuntimeを保持する。
        /// </summary>
        private CoreRuntime? _core;
        /// <summary>
        /// 構築に必要なIsActiveを保持する。
        /// </summary>
        private Func<bool>? _isActive;

        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal TimeStopStageSettings Settings => _settings!;
        /// <summary>
        /// Pack内のAssetを取得する管理部品を保持する。
        /// </summary>
        internal AssetManager Assets => _assets!;
        /// <summary>
        /// Native Resourceを確定するCore Runtimeを保持する。
        /// </summary>
        internal CoreRuntime Core => _core!;
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を保持する。
        /// </summary>
        internal Func<bool> IsActive => _isActive!;

        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(TimeStopStageSettings value) {

            _settings = value;
            return this;

        }
        /// <summary>
        /// Pack内のAssetを取得する管理部品を指定する。
        /// </summary>
        /// <param name = "value">Pack内のAssetを取得する管理部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithAssets(AssetManager value) {

            _assets = value;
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
        /// 表示期間と所有者の有効状態を判定する述語を指定する。
        /// </summary>
        /// <param name = "value">表示期間と所有者の有効状態を判定する述語</param>
        /// <returns>このBuilder</returns>
        public Builder WithIsActive(Func<bool> value) {

            _isActive = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのTimeStopStageEffect</returns>
        public TimeStopStageEffect Build() {

            List<string> missing = [];
            if (_settings is null) {

                missing.Add(nameof(Settings));

            }

            if (_assets is null) {

                missing.Add(nameof(Assets));

            }

            if (_core is null) {

                missing.Add(nameof(Core));

            }

            if (_isActive is null) {

                missing.Add(nameof(IsActive));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("TimeStopStageEffect.Builder missing: " + string.Join(", ", missing));

            }

            return new TimeStopStageEffect(this);

        }

    }

}
