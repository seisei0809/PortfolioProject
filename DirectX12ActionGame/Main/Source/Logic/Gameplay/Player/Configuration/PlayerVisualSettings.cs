using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerが所有するParticleの複製元と個数、共通行動のGroupを定義する。
/// </summary>
public sealed class PlayerVisualSettings : IValidatable {

    /// <summary>
    /// 空中足場の所有Visual Groupを取得または設定する。
    /// </summary>
    public string AirPlatformGroup { get; set; } = string.Empty;
    /// <summary>
    /// 強攻撃の溜めの所有Visual Groupを取得または設定する。
    /// </summary>
    public string HeavyChargeGroup { get; set; } = string.Empty;
    /// <summary>
    /// 所有する妖精の配置と飛行設定を取得または設定する。
    /// </summary>
    public PlayerCompanionSettings Companions { get; set; } = new();
    /// <summary>
    /// Particle定義ごとの必要数を取得または設定する。
    /// </summary>
    public List<PlayerVisualPoolSettings> Pools { get; set; } = [];
    /// <summary>
    /// 初期準備中に未使用の表示を置くWorld位置を取得または設定する。
    /// </summary>
    public float[] PoolPosition { get; set; } = [];
    /// <summary>
    /// 単発表示で先読みするParticle定義を取得または設定する。
    /// </summary>
    public string[] Preload { get; set; } = [];
    /// <summary>
    /// 単発Particleの同時再生上限を取得または設定する。
    /// </summary>
    public int MaximumActive { get; set; } = 64;
    /// <summary>
    /// 複製元・個数と共通行動に必要な表示枠を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(AirPlatformGroup, path + ".airPlatformGroup");
        SettingsValidation.Text(HeavyChargeGroup, path + ".heavyChargeGroup");
        SettingsValidation.NotNull(Companions, path + ".companions", "妖精の設定を指定してください。");
        Companions.Validate(path + ".companions");
        SettingsValidation.Require(Pools is { Count: > 0 } && Pools.All(pool => pool is not null), path + ".pools", "表示プールを指定してください。");
        SettingsValidation.Require(PoolPosition is { Length: 3 } && PoolPosition.All(float.IsFinite), path + ".poolPosition", "XYZには有限値を指定してください。");
        foreach (PlayerVisualPoolSettings pool in Pools) {

            pool.Validate(path + ".pools");

        }
        SettingsValidation.Require(Pools.Count(pool => pool.Group == AirPlatformGroup) == 1 &&
            Pools.Single(pool => pool.Group == AirPlatformGroup).Count == 1, path + ".airPlatformGroup", "足場を一つ指定してください。");
        SettingsValidation.Require(Pools.Count(pool => pool.Group == HeavyChargeGroup) == 1 &&
            Pools.Single(pool => pool.Group == HeavyChargeGroup).Count == 1, path + ".heavyChargeGroup", "チャージの表示を一つ指定してください。");
        SettingsValidation.Require(Preload is not null && Preload.All(effect => !string.IsNullOrWhiteSpace(effect)), path + ".preload", "エフェクトのパスを指定してください。");
        SettingsValidation.Require(MaximumActive > 0, path + ".maximumActive", "上限には正の値を指定してください。");

    }

}
