
namespace Seisei3DActionGame.Rendering;

/// <summary>
/// RenderSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class RenderSettings {

    /// <summary>
    /// Clear Colorを取得または設定する。
    /// </summary>
    public float[] ClearColor { get; set; } = [0.0f, 0.0f, 0.1f, 1.0f];
    /// <summary>
    /// Normal Mapping Enabledを取得または設定する。
    /// </summary>
    public bool NormalMappingEnabled { get; set; }
    /// <summary>
    /// Gpu Instancing Enabledを取得または設定する。
    /// </summary>
    public bool GpuInstancingEnabled { get; set; } = true;
    /// <summary>
    /// Bloom Enabledを取得または設定する。
    /// </summary>
    public bool BloomEnabled { get; set; } = true;
    /// <summary>
    /// Particle Trail Enabledを取得または設定する。
    /// </summary>
    public bool ParticleTrailEnabled { get; set; } = true;
    /// <summary>
    /// Gets or sets whether the engine debug UI is enabled.
    /// </summary>
    public bool DebugUiEnabled { get; set; }
    /// <summary>
    /// Gets or sets whether physics debug drawing is enabled.
    /// </summary>
    public bool PhysicsDebugDrawEnabled { get; set; }
    /// <summary>
    /// Sway Enabledを取得または設定する。
    /// </summary>
    public bool SwayEnabled { get; set; } = true;
    /// <summary>
    /// Bloom Thresholdを取得または設定する。
    /// </summary>
    public float BloomThreshold { get; set; } = 0.8f;
    /// <summary>
    /// Bloom Kneeを取得または設定する。
    /// </summary>
    public float BloomKnee { get; set; } = 0.5f;
    /// <summary>
    /// Bloom Strengthを取得または設定する。
    /// </summary>
    public float BloomStrength { get; set; } = 0.3f;
    /// <summary>
    /// Bloom Blur Scaleを取得または設定する。
    /// </summary>
    public float BloomBlurScale { get; set; } = 3.0f;
    /// <summary>
    /// 受信範囲より光源側へ遮蔽物を含める距離を取得または設定する。
    /// </summary>
    public float DirectionalShadowDistance { get; set; } = 30.0f;
    /// <summary>
    /// 視錐台へ合わせる正射影の最小幅と高さを取得または設定する。
    /// </summary>
    public float DirectionalShadowSize { get; set; } = 30.0f;
    /// <summary>
    /// Directional Shadow Near Zを取得または設定する。
    /// </summary>
    public float DirectionalShadowNearZ { get; set; } = 0.1f;
    /// <summary>
    /// Light Cameraの最小Farを取得または設定する。受信範囲を収める場合は自動で伸ばす。
    /// </summary>
    public float DirectionalShadowFarZ { get; set; } = 70.0f;
    /// <summary>
    /// Cameraから影を表示する視錐台の奥行き（m）を取得または設定する。
    /// </summary>
    public float DirectionalShadowViewDistance { get; set; } = 30.0f;
    /// <summary>
    /// 近景の影を担当する終了距離（Cameraからのm）を取得または設定する。
    /// </summary>
    public float DirectionalShadowNearSplit { get; set; } = 8.0f;
    /// <summary>
    /// 中景の影を担当する終了距離（Cameraからのm）を取得または設定する。
    /// </summary>
    public float DirectionalShadowMiddleSplit { get; set; } = 20.0f;
    /// <summary>
    /// Cascade末尾で次の影へ補間する区間の割合を取得または設定する。
    /// </summary>
    public float DirectionalShadowBlendFraction { get; set; } = 0.1f;

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate() {

        SettingsValidation.NotNull(ClearColor, "clearColor", "four values required");
        SettingsValidation.Require(ClearColor.Length == 4, "clearColor", "four values required");

        float[] finiteValues = [..ClearColor, BloomThreshold, BloomKnee, BloomStrength, BloomBlurScale, DirectionalShadowDistance, DirectionalShadowSize, DirectionalShadowNearZ, DirectionalShadowFarZ, DirectionalShadowViewDistance, DirectionalShadowNearSplit, DirectionalShadowMiddleSplit, DirectionalShadowBlendFraction];
        SettingsValidation.Require(finiteValues.All(value => float.IsFinite(value)), "rendering", "all values must be finite");

        SettingsValidation.Number(BloomThreshold, "bloomThreshold", 0.0f);
        SettingsValidation.Number(BloomKnee, "bloomKnee", 0.0f);
        SettingsValidation.Number(BloomStrength, "bloomStrength", 0.0f);
        SettingsValidation.Number(BloomBlurScale, "bloomBlurScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(DirectionalShadowDistance, "directionalShadowDistance", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(DirectionalShadowSize, "directionalShadowSize", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(DirectionalShadowNearZ, "directionalShadowNearZ", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(DirectionalShadowFarZ > DirectionalShadowNearZ, "directionalShadowFarZ", "must be greater than directionalShadowNearZ");
        SettingsValidation.Number(DirectionalShadowViewDistance, "directionalShadowViewDistance", 0.0f, inclusiveMinimum: false);

        SettingsValidation.Number(DirectionalShadowNearSplit, "directionalShadowNearSplit", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(DirectionalShadowMiddleSplit > DirectionalShadowNearSplit, "directionalShadowMiddleSplit", "must be greater than directionalShadowNearSplit");
        SettingsValidation.Require(DirectionalShadowMiddleSplit < DirectionalShadowViewDistance, "directionalShadowMiddleSplit", "must be less than directionalShadowViewDistance");
        SettingsValidation.Number(DirectionalShadowBlendFraction, "directionalShadowBlendFraction", 0.0f, 0.5f);

    }

}
