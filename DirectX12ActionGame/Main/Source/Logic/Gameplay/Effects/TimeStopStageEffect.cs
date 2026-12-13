using Seisei3DActionGame.Gameplay;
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
    /// ロード中に準備し、成立時は有効化する投影を保持する。
    /// </summary>
    private Decal? _surface;
    /// <summary>
    /// 表示用Surfaceを取得する。未作成なら例外にする。
    /// </summary>
    private Decal Surface => _surface ?? throw new InvalidOperationException("時間停止の表示Surfaceが未作成。");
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
    /// 検証済みBuilderの値を、このTimeStopStageEffectへ固定する。
    /// </summary>
    /// <param name="builder">必須項目を確認した構築設定</param>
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
        foreach (string texture in _material.Textures.Values) {

            assets.LoadTextureAsync(texture);

        }

    }

    /// <summary>
    /// 投影を非表示にして登録を解除する。
    /// </summary>
    public void Dispose() {

        Stop();
        _surface?.Dispose();
        _surface = null;

    }

    /// <summary>
    /// 非再生中も投影用MaterialとPSOをロード中に確定する。
    /// </summary>
    /// <returns>Core更新後の表示Resourceがあるか</returns>
    internal bool TryPrepare() {

        // 画像を参照するCustom Materialでも、Decode完了前にGPU確定しない。
        foreach (string texture in _material.Textures.Values) {

            _assets.ThrowIfTextureLoadFailed(texture);
            if (!_assets.IsTextureLoaded(texture)) {

                return false;

            }

        }
        if (_surface is null) {

            _surface = new Decal(_core, _material) { Visible = false };
            _surface.SetOverlay();

        }

        return true;

    }
    /// <summary>
    /// 中心と実継続秒を固定して再生を開始する。
    /// </summary>
    /// <param name="center">開始時のWorld位置。Yは足元の真下にある地面の高さ</param>
    /// <param name="duration">外部の総実秒数</param>
    internal void Begin(Vector3 center, float duration) {

        if (!float.IsFinite(duration) || duration <= 0.0f || !float.IsFinite(center.X) || !float.IsFinite(center.Y) || !float.IsFinite(center.Z)) {

            throw new ArgumentOutOfRangeException(nameof(duration), "指定された値が許容範囲外です。");

        }

        _center = center;
        _elapsed = 0.0f;
        _duration = duration;
        _playing = true;
        Render();

    }
    /// <summary>
    /// 実時間だけで再生曲線を進める。
    /// </summary>
    /// <param name="deltaSeconds">実経過秒</param>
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

        Surface.Transform.Position = [_center.X,
            _center.Y + (_settings.ProjectionHeightAbove - _settings.ProjectionDepthBelow) * 0.5f, _center.Z];
        Surface.Transform.Scale = [_settings.Radius * 2,
            _settings.ProjectionHeightAbove + _settings.ProjectionDepthBelow, _settings.Radius * 2];
        _material.SetVector4("CustomVector0", new Vector4(_center.X, _center.Y, _center.Z, _settings.Radius));
        _material.SetVector4("CustomVector1", new Vector4(_elapsed, _duration, MathF.Min(_settings.ExpandSeconds,
            _duration), MathF.Min(_settings.FadeSeconds, _duration)));
        Surface.Visible = true;

    }
    /// <summary>
    /// 突然の無効化・死亡・再戦では即座に非表示にする。
    /// </summary>
    internal void Stop() {

        _playing = false;
        if (_surface is not null) {

            _surface.Visible = false;

        }

    }

    /// <summary>
    /// Shaderの必須パラメータと加算合成を検証する。
    /// </summary>
    private void ValidateMaterial() {

        SettingsValidation.Require(_material.BlendMode == MaterialBlendMode.Additive, _material.AssetPath,
            "空間演出のマテリアルにはAdditiveを指定してください。");

        foreach (string name in new[] {

            "Shininess",
            "ShadowThreshold",
            "ShadowSmoothness",
            "SpecularStrength"

        }

        ) {

            SettingsValidation.Require(_material.Parameters.TryGetValue(name,
                out float[]? value) && value.Length == 1 && float.IsFinite(value[0]) && value[0] > 0.0f,
                $"{_material.AssetPath}.{name}", "正の有限値を指定してください。");

        }

        foreach (string name in new[] {

            "DiffuseColor",
            "SpecularColor",
            "EmissiveColor",
            "AmbientColor"

        }

        ) {

            SettingsValidation.Require(_material.Parameters.TryGetValue(name,
                out float[]? value) && value.Length == 4 && value.All(v => float.IsFinite(v) && v >= 0.0f),
                $"{_material.AssetPath}.{name}", "色の四要素には0以上の有限値を指定してください。");

        }

        SettingsValidation.Require(_material.Parameters["AmbientColor"][1] > 0, $"{_material.AssetPath}.AmbientColor",
            "外へ広がる波紋の速度には正の値を指定してください。");

        _material.Parameters.TryGetValue("ShadeColor", out float[]? shape);
        SettingsValidation.NotNull(shape, $"{_material.AssetPath}.ShadeColor", "ShadeColorを指定してください。");
        SettingsValidation.Require(shape.Length == 4 && shape.All(v => float.IsFinite(v)),
            $"{_material.AssetPath}.ShadeColor", "四つの有限値を指定してください。");
        SettingsValidation.Require(shape[0] >= 0, $"{_material.AssetPath}.ShadeColor", "変形量には0以上を指定してください。");
        SettingsValidation.Require(shape[1] < shape[2] && shape[1] >= -1 && shape[2] <= 1,
            $"{_material.AssetPath}.ShadeColor", "円弧の境界値は-1から1の範囲で昇順に指定してください。");
        SettingsValidation.Require(shape[3] >= 0 && shape[3] < 1, $"{_material.AssetPath}.ShadeColor", "減衰の開始位置は0以上1未満にしてください。");

        SettingsValidation.Require(_material.Parameters["DiffuseColor"][3] >= 0 && _material.Parameters["DiffuseColor"][3] < 1,
            $"{_material.AssetPath}.DiffuseColor", "導入の内側の比率は0以上1未満にしてください。");
        SettingsValidation.Require(_material.Parameters["SpecularColor"][3] > 0, $"{_material.AssetPath}.SpecularColor",
            "外周の幅には正の値を指定してください。");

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
        internal TimeStopStageSettings Settings => BuilderValidation.Required(_settings, nameof(Settings));
        /// <summary>
        /// Pack内のAssetを取得する管理部品を保持する。
        /// </summary>
        internal AssetManager Assets => BuilderValidation.Required(_assets, nameof(Assets));
        /// <summary>
        /// Native機能を呼ぶCoreRuntimeを取得する。
        /// </summary>
        internal CoreRuntime Core => BuilderValidation.Required(_core, nameof(Core));
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を保持する。
        /// </summary>
        internal Func<bool> IsActive => BuilderValidation.Required(_isActive, nameof(IsActive));

        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name="value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(TimeStopStageSettings value) {

            _settings = value;
            return this;

        }
        /// <summary>
        /// Pack内のAssetを取得する管理部品を指定する。
        /// </summary>
        /// <param name="value">Pack内のAssetを取得する管理部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithAssets(AssetManager value) {

            _assets = value;
            return this;

        }
        /// <summary>
        /// Native機能を呼ぶCoreRuntimeを指定する。
        /// </summary>
        /// <param name="value">Native機能を呼ぶCoreRuntime</param>
        /// <returns>このBuilder</returns>
        public Builder WithCore(CoreRuntime value) {

            _core = value;
            return this;

        }
        /// <summary>
        /// 表示期間と所有者の有効状態を判定する述語を指定する。
        /// </summary>
        /// <param name="value">表示期間と所有者の有効状態を判定する述語</param>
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

                throw new InvalidOperationException("TimeStopStageEffect.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new TimeStopStageEffect(this);

        }

    }

}
