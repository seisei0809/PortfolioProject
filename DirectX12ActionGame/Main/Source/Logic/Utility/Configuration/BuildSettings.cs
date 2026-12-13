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
    /// 物理を進める固定の間隔（秒）を取得または設定する。
    /// </summary>
    public float FixedDeltaSeconds { get; set; } = 1.0f / 60.0f;

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate() {

        SettingsValidation.NotNull(Gravity, "physics.gravity", "三つの有限値を指定してください。");
        SettingsValidation.Require(Gravity.Length == 3, "physics.gravity", "三つの値を指定してください。");
        SettingsValidation.Require(Gravity.All(value => float.IsFinite(value)), "physics.gravity", "各要素に有限値を指定してください。");
        SettingsValidation.Number(FixedDeltaSeconds, "physics.fixedDeltaSeconds", 0.0f, inclusiveMinimum: false);

    }

}

/// <summary>
/// 音声の全体設定として外部から指定する値をまとめる。
/// </summary>
public sealed class AudioBuildSettings {

    /// <summary>
    /// 音源・聞く位置（カメラ）の速さで音の高さを変えるドップラーの強さを取得または設定する。0で無効、1で現実と同じ強さ。
    /// </summary>
    public float DopplerFactor { get; set; } = 1.0f;

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    internal void Validate() => SettingsValidation.Number(DopplerFactor, "audio.dopplerFactor", 0.0f);

}

/// <summary>
/// 描画の容量（読み込めるTextureの数と、1Frameに描けるSpriteと文字の数）をまとめる。
/// ゲームの規模に合わせて、Engineを作り直さずに上限を変える。
/// </summary>
public sealed class CapacityBuildSettings {

    /// <summary>
    /// 読み込めるTextureの数を取得または設定する。
    /// </summary>
    public uint Textures { get; set; } = 256;
    /// <summary>
    /// 1Frameに描けるSpriteと文字の数を取得または設定する。
    /// </summary>
    public uint Sprites { get; set; } = 4096;
    /// <summary>
    /// 同時に再生できる粒子の効果の数を取得または設定する。
    /// </summary>
    public uint ParticleEffects { get; set; } = 128;
    /// <summary>
    /// 1つの粒子の効果が持てる粒の数を取得または設定する。
    /// </summary>
    public uint ParticlesPerEffect { get; set; } = 128;
    /// <summary>
    /// 1Frameに描ける粒の数（全効果の合計）を取得または設定する。
    /// </summary>
    public uint Particles { get; set; } = 4096;
    /// <summary>
    /// 同時に再生できるEffekseerのInstance数を取得または設定する。
    /// </summary>
    public uint EffekseerInstances { get; set; } = 4000;

    /// <summary>
    /// 容量がCoreの受け付ける範囲かを検証する。
    /// </summary>
    internal void Validate() {

        SettingsValidation.Require(Textures is >= 16 and <= 65536, "capacity.textures", "16から65536の範囲で指定してください。");
        SettingsValidation.Require(Sprites is >= 16 and <= 1048576, "capacity.sprites", "16から1048576の範囲で指定してください。");
        SettingsValidation.Require(ParticleEffects is >= 1 and <= 65536, "capacity.particleEffects", "1から65536の範囲で指定してください。");
        SettingsValidation.Require(ParticlesPerEffect is >= 1 and <= 65536, "capacity.particlesPerEffect", "1から65536の範囲で指定してください。");
        SettingsValidation.Require(Particles is >= 16 and <= 65536, "capacity.particles", "16から65536の範囲で指定してください。");
        SettingsValidation.Require(EffekseerInstances is >= 16 and <= 100000, "capacity.effekseerInstances", "16から100000の範囲で指定してください。");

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
    /// Windowに使うPack内の正方形PNG。空文字なら既定のIconを使う。
    /// </summary>
    public string WindowIcon { get; set; } = string.Empty;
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
    /// Back Bufferの枚数を取得または設定する。
    /// </summary>
    public uint BackBufferCount { get; set; } = 2;
    /// <summary>
    /// 影のTextureの解像度を取得または設定する。
    /// </summary>
    public uint ShadowMapSize { get; set; } = 4096;
    /// <summary>
    /// Asset Packを取得または設定する。
    /// </summary>
    public string AssetPack { get; set; } = "GameAssets.pack";
    /// <summary>
    /// Sceneを取得または設定する。
    /// </summary>
    public string Scene { get; set; } = string.Empty;
    /// <summary>
    /// 入力のAction MapのJSONのPathを取得または設定する。
    /// </summary>
    public string InputActions { get; set; } = "Input/InputActions.json";
    /// <summary>
    /// Physicsを取得または設定する。
    /// </summary>
    public PhysicsBuildSettings Physics { get; set; } = new();
    /// <summary>
    /// 音声の全体設定を取得または設定する。
    /// </summary>
    public AudioBuildSettings Audio { get; set; } = new();
    /// <summary>
    /// 描画の容量を取得または設定する。
    /// </summary>
    public CapacityBuildSettings Capacity { get; set; } = new();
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
        using Stream stream = DataValidation.Required(assembly.GetManifestResourceStream("Seisei3DActionGame.Config.BuildSetting.json"),
            "埋め込まれたBuildSetting.jsonが見つかりません。変更後にMainを再ビルドしてください。");
        BuildSettings settings = DataSerializer.Deserialize<BuildSettings>(stream, "BuildSetting.json");
        settings.Validate();
        return settings;

    }

    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate() {

        SettingsValidation.Text(WindowTitle, "windowTitle");
        SettingsValidation.NotNull(WindowIcon, "windowIcon", "空の文字列か、パック内のPNGパスを指定してください。");
        SettingsValidation.Require(!WindowIcon.Contains('\0') && (WindowIcon.Length == 0 || WindowIcon.EndsWith(".png",
            StringComparison.OrdinalIgnoreCase)), "windowIcon", "空の文字列か、NUL文字を含まないパック内のPNGパスを指定してください。");
        SettingsValidation.Text(AssetPack, "assetPack");
        SettingsValidation.Text(Scene, "scene");
        SettingsValidation.Text(InputActions, "inputActions");
        SettingsValidation.Require(WindowWidth != 0 && WindowHeight != 0, "windowSize", "区間の長さには正の値を指定してください。");
        SettingsValidation.Require(ReferenceWidth != 0 && ReferenceHeight != 0, "referenceResolution",
            "基準解像度には正の値を指定してください。");
        SettingsValidation.Require(BackBufferCount is 2 or 3, "backBufferCount", "2または3を指定してください。");
        SettingsValidation.Require(ShadowMapSize is >= 256 and <= 8192, "shadowMapSize", "256から8192の範囲で指定してください。");
        SettingsValidation.Require(WindowMode.Equals("Windowed",
            StringComparison.OrdinalIgnoreCase) || WindowMode.Equals("Fullscreen", StringComparison.OrdinalIgnoreCase),
            "windowMode", "WindowedまたはFullscreenを指定してください。");
        SettingsValidation.NotNull(Physics, "physics", "物理の設定がありません。");
        Physics.Validate();
        SettingsValidation.NotNull(Audio, "audio", "音声の設定がありません。");
        Audio.Validate();
        SettingsValidation.NotNull(Capacity, "capacity", "描画の容量の設定がありません。");
        Capacity.Validate();
        SettingsValidation.NotNull(Rendering, "rendering", "描画の設定がありません。");
        Rendering.Validate();

    }

}
