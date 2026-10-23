using Seisei3DActionGame.Gameplay;
using System.Reflection;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Configuration;

/// <summary>
/// PhysicsBuildSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class PhysicsBuildSettings {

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
    internal void Validate() {

        SettingsValidation.NotNull(Gravity, "physics.gravity", "three finite values required");
        SettingsValidation.Require(Gravity.Length == 3, "physics.gravity", "three values required");
        SettingsValidation.Require(Gravity.All(value => float.IsFinite(value)), "physics.gravity", "finite values required");
        SettingsValidation.Number(FixedDeltaSeconds, "physics.fixedDeltaSeconds", 0.0f, inclusiveMinimum: false);

    }

}

/// <summary>
/// BuildSettingsとして外部から指定する値をまとめる。
/// </summary>
public sealed class BuildSettings {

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
    public string Scene { get; set; } = "Scenes/BossBattle.scene.json";
    /// <summary>
    /// Input Action Map Assetを取得または設定する。
    /// </summary>
    public string InputActions { get; set; } = "Input/InputActions.json";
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
    public static BuildSettings Load() {

        // 実行Assemblyへ埋め込んだJSONをManifest Resource名から開く。
        Assembly assembly = Assembly.GetExecutingAssembly();
        using Stream stream = DataValidation.Required(assembly.GetManifestResourceStream("Seisei3DActionGame.Config.BuildSetting.json"), "Embedded BuildSetting.json was not found. Rebuild Main after changing BuildSetting.json.");
        BuildSettings settings = DataSerializer.Deserialize<BuildSettings>(stream, "BuildSetting.json");
        settings.Validate();
        return settings;

    }

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate() {

        SettingsValidation.Text(WindowTitle, "windowTitle");
        SettingsValidation.Text(AssetPack, "assetPack");
        SettingsValidation.Text(Scene, "scene");
        SettingsValidation.Text(InputActions, "inputActions");
        SettingsValidation.Require(WindowWidth != 0 && WindowHeight != 0, "windowSize", "window size must be greater than zero");
        SettingsValidation.Require(ReferenceWidth != 0 && ReferenceHeight != 0, "referenceResolution", "reference resolution must be greater than zero");
        SettingsValidation.Require(BackBufferCount is 2 or 3, "backBufferCount", "must be 2 or 3");
        SettingsValidation.Require(ShadowMapSize is >= 256 and <= 8192, "shadowMapSize", "must be between 256 and 8192");
        SettingsValidation.Require(WindowMode.Equals("Windowed", StringComparison.OrdinalIgnoreCase) || WindowMode.Equals("Fullscreen", StringComparison.OrdinalIgnoreCase), "windowMode", "must be Windowed or Fullscreen");
        SettingsValidation.NotNull(Physics, "physics", "physics settings are missing");
        Physics.Validate();
        SettingsValidation.NotNull(Rendering, "rendering", "rendering settings are missing");
        Rendering.Validate();

    }

}
