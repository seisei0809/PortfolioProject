using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常個体と独立して放つ光の本数・広がり・時間差を保持する。
/// </summary>
public sealed class BossFinishBarrageSettings : IValidatable {

    /// <summary>
    /// 追加で放つ光の束の本数を取得または設定する。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// 直進する束を配置する円盤の最大半径を取得または設定する。
    /// </summary>
    public float Spread { get; set; }
    /// <summary>
    /// 最初と最後の発射の間隔を取得または設定する。
    /// </summary>
    public float LaunchWindow { get; set; }
    /// <summary>
    /// 一筋の光と軌跡の表示倍率を取得または設定する。
    /// </summary>
    public float Scale { get; set; }
    /// <summary>
    /// 正の本数と有限の表示値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Count > 0, path + ".count", "positive trail count required");
        SettingsValidation.Number(Spread, path + ".spread", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LaunchWindow, path + ".launchWindow", 0);
        SettingsValidation.Number(Scale, path + ".scale", 0, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
