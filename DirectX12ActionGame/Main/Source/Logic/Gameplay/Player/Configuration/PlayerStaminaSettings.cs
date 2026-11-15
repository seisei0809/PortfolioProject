using Seisei3DActionGame.Data;
using static Seisei3DActionGame.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 回避に使うスタミナの消費と回復。
/// </summary>
public sealed class PlayerStaminaSettings : IValidatable {

    /// <summary>
    /// 回避1回の消費量を取得または設定する。
    /// </summary>
    public float DodgeCost { get; set; }
    /// <summary>
    /// 最大スタミナに対する1秒あたりの回復割合を取得または設定する。0.4なら毎秒40%回復する。
    /// </summary>
    public float RegenRatioPerSecond { get; set; }
    /// <summary>
    /// 消費してから回復が始まるまでの秒数を取得または設定する。
    /// </summary>
    public float RegenDelay { get; set; }
    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: DodgeCost, path: path + ".dodgeCost");
        Number(value: RegenRatioPerSecond, path: path + ".regenRatioPerSecond");
        Number(value: RegenDelay, path: path + ".regenDelay");

    }

}
