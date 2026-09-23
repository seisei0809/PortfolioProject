namespace Seisei3DActionGame.Rendering;

/// <summary>
/// RenderSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class RenderSettings
{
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
    /// Directional Shadow Distanceを取得または設定する。
    /// </summary>
    public float DirectionalShadowDistance { get; set; } = 8.0f;
    /// <summary>
    /// Directional Shadow Sizeを取得または設定する。
    /// </summary>
    public float DirectionalShadowSize { get; set; } = 9.0f;
    /// <summary>
    /// Directional Shadow Near Zを取得または設定する。
    /// </summary>
    public float DirectionalShadowNearZ { get; set; } = 0.1f;
    /// <summary>
    /// Directional Shadow Far Zを取得または設定する。
    /// </summary>
    public float DirectionalShadowFarZ { get; set; } = 20.0f;
    /// <summary>
    /// Directional Shadow Strengthを取得または設定する。
    /// </summary>
    public float DirectionalShadowStrength { get; set; } = 0.9f;

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate()
    {
        if (ClearColor is null || ClearColor.Length != 4)
        {
            throw new InvalidDataException("clearColor must contain four values.");
        }
        /// <summary>
        /// finiteValuesを保持する。
        /// </summary>
        float[] finiteValues =
        [
            .. ClearColor,
            BloomThreshold,
            BloomKnee,
            BloomStrength,
            BloomBlurScale,
            DirectionalShadowDistance,
            DirectionalShadowSize,
            DirectionalShadowNearZ,
            DirectionalShadowFarZ,
            DirectionalShadowStrength
        ];
        if (finiteValues.Any(value => !float.IsFinite(value)) ||
            BloomThreshold < 0.0f ||
            BloomKnee < 0.0f ||
            BloomStrength < 0.0f ||
            BloomBlurScale <= 0.0f ||
            DirectionalShadowDistance <= 0.0f ||
            DirectionalShadowSize <= 0.0f ||
            DirectionalShadowNearZ <= 0.0f ||
            DirectionalShadowFarZ <= DirectionalShadowNearZ ||
            DirectionalShadowStrength is < 0.0f or > 1.0f)
        {
            throw new InvalidDataException("Rendering settings are invalid.");
        }
    }
}
