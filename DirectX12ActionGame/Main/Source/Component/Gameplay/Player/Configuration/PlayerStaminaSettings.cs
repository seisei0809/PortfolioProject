using Seisei3DActionGame.Data;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 回避に使うスタミナの消費と回復。
/// </summary>
public sealed class PlayerStaminaSettings : IValidatable {

    /// <summary>
    /// 回避1回の消費量を取得または設定する。
    /// </summary>
    public float DodgeCost { get; set; } = 35.0f;
    /// <summary>
    /// 1秒あたりの回復量を取得または設定する。
    /// </summary>
    public float RegenPerSecond { get; set; } = 40.0f;
    /// <summary>
    /// 消費してから回復が始まるまでの秒数を取得または設定する。
    /// </summary>
    public float RegenDelay { get; set; } = 0.6f;

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: DodgeCost, path: path + ".dodgeCost");
        Number(value: RegenPerSecond, path: path + ".regenPerSecond");
        Number(value: RegenDelay, path: path + ".regenDelay");

    }

}
