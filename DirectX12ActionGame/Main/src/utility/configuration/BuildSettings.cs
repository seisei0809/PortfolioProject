using System.Reflection;
using System.Text.Json;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Configuration;

/// <summary>
/// PhysicsBuildSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class PhysicsBuildSettings
{
    /// <summary>
    /// Gravityを取得または設定する。
    /// </summary>
    public float[] Gravity { get; set; } = [0.0f, -9.81f, 0.0f];
    /// <summary>
    /// Fixed Delta Secondsを取得または設定する。
    /// </summary>
    public float FixedDeltaSeconds { get; set; } = 1.0f / 60.0f;

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate()
    {
        if (Gravity is null || Gravity.Length != 3 ||
            Gravity.Any(value => !float.IsFinite(value)) ||
            !float.IsFinite(FixedDeltaSeconds) ||
            FixedDeltaSeconds <= 0.0f)
        {
            throw new InvalidDataException("Physics build settings are invalid.");
        }
    }
}

/// <summary>
/// BuildSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class BuildSettings
{
    /// <summary>
    /// Window Titleを取得または設定する。
    /// </summary>
    public string WindowTitle { get; set; } = "Seisei 3D Action Game";
    /// <summary>
    /// Window Widthを取得または設定する。
    /// </summary>
    public uint WindowWidth { get; set; } = 1280;
    /// <summary>
    /// Window Heightを取得または設定する。
    /// </summary>
    public uint WindowHeight { get; set; } = 720;
    /// <summary>
    /// Reference Widthを取得または設定する。
    /// </summary>
    public uint ReferenceWidth { get; set; } = 1280;
    /// <summary>
    /// Reference Heightを取得または設定する。
    /// </summary>
    public uint ReferenceHeight { get; set; } = 720;
    /// <summary>
    /// Window Modeを取得または設定する。
    /// </summary>
    public string WindowMode { get; set; } = "Windowed";
    /// <summary>
    /// VSyncを取得または設定する。
    /// </summary>
    public bool VSync { get; set; } = true;
    /// <summary>
    /// Back Buffer Countを取得または設定する。
    /// </summary>
    public uint BackBufferCount { get; set; } = 2;
    /// <summary>
    /// Shadow Map Sizeを取得または設定する。
    /// </summary>
    public uint ShadowMapSize { get; set; } = 4096;
    /// <summary>
    /// Asset Packを取得または設定する。
    /// </summary>
    public string AssetPack { get; set; } = "GameAssets.pack";
    /// <summary>
    /// Sceneを取得または設定する。
    /// </summary>
    public string Scene { get; set; } = "Scenes/Main.scene.json";
    /// <summary>
    /// Physicsを取得または設定する。
    /// </summary>
    public PhysicsBuildSettings Physics { get; set; } = new();
    /// <summary>
    /// Renderingを取得または設定する。
    /// </summary>
    public RenderSettings Rendering { get; set; } = new();

    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <returns>読み込んだ値を返す。</returns>
    public static BuildSettings Load()
    {
        // 実行Assemblyへ埋め込んだJSONをManifest Resource名から開く。
        /// <summary>
        /// assemblyを保持する。
        /// </summary>
        Assembly assembly = Assembly.GetExecutingAssembly();
        /// <summary>
        /// streamを保持する。
        /// </summary>
        using Stream stream = assembly.GetManifestResourceStream("Seisei3DActionGame.Config.BuildSetting.json")
            ?? throw new InvalidOperationException(
                "Embedded BuildSetting.json was not found. Rebuild Main after changing BuildSetting.json.");

        /// <summary>
        /// settingsを保持する。
        /// </summary>
        BuildSettings? settings = JsonSerializer.Deserialize<BuildSettings>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (settings is null)
        {
            throw new InvalidDataException("Embedded BuildSetting.json is empty or invalid.");
        }

        settings.Validate();
        return settings;
    }

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate()
    {
        if (string.IsNullOrWhiteSpace(WindowTitle) ||
            string.IsNullOrWhiteSpace(AssetPack) ||
            string.IsNullOrWhiteSpace(Scene))
        {
            throw new InvalidDataException("Window title, asset pack, and scene must not be empty.");
        }
        if (WindowWidth == 0 || WindowHeight == 0)
        {
            throw new InvalidDataException("Window size must be greater than zero.");
        }
        if (ReferenceWidth == 0 || ReferenceHeight == 0)
        {
            throw new InvalidDataException("Reference resolution must be greater than zero.");
        }
        if (BackBufferCount is < 2 or > 3)
        {
            throw new InvalidDataException("backBufferCount must be 2 or 3.");
        }
        if (ShadowMapSize is < 256 or > 8192)
        {
            throw new InvalidDataException("shadowMapSize must be between 256 and 8192.");
        }
        if (!WindowMode.Equals("Windowed", StringComparison.OrdinalIgnoreCase) &&
            !WindowMode.Equals("Fullscreen", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("windowMode must be Windowed or Fullscreen.");
        }
        (Physics ?? throw new InvalidDataException("physics settings are missing.")).Validate();
        (Rendering ?? throw new InvalidDataException("rendering settings are missing.")).Validate();
    }
}
