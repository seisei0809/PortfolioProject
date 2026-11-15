using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 衝撃の効果と、その場所の床へ残すデカールの対応を保持する。
/// </summary>
public sealed class SurfaceDecalMap : IValidatable {

    /// <summary>
    /// 同時に表示する跡の上限を取得する。
    /// </summary>
    public int MaximumActive { get; init; } = 32;
    /// <summary>
    /// 発生位置より上から床を探す高さ（m）を取得する。
    /// </summary>
    public float ProbeAbove { get; init; } = 2;
    /// <summary>
    /// 床を探すRayの全長（m）を取得する。
    /// </summary>
    public float ProbeDistance { get; init; } = 12;
    /// <summary>
    /// 空中の衝撃を床の跡にしないため、発生位置と床の間に許す距離（m）を取得する。
    /// </summary>
    public float MaximumSurfaceDistance { get; init; } = 2;
    /// <summary>
    /// Effekseer Asset Pathごとの床の跡を取得する。
    /// </summary>
    public required Dictionary<string, SurfaceDecalSettings> Effects { get; init; }
    /// <summary>
    /// 上限・検索範囲・個別の跡を確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(MaximumActive > 0, path + ".maximumActive", "同時表示数は正の値にしてください。");
        SettingsValidation.Number(ProbeAbove, path + ".probeAbove");
        SettingsValidation.Number(ProbeDistance, path + ".probeDistance", ProbeAbove, inclusiveMinimum: false);
        SettingsValidation.Number(MaximumSurfaceDistance, path + ".maximumSurfaceDistance");
        SettingsValidation.NotNull(Effects, path + ".effects", "床へ残す跡の定義が必要です。");
        foreach ((string key, SurfaceDecalSettings value) in Effects) {

            SettingsValidation.Text(key, path + ".effects");
            SettingsValidation.Part(value, path + ".effects." + key);

        }

    }

}
