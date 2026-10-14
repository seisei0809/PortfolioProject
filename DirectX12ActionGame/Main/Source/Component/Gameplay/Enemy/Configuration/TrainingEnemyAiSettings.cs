using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の接近と攻撃の判断。
/// </summary>
public sealed class TrainingEnemyAiSettings {

    /// <summary>
    /// 行動方針の種類を取得または設定する。
    /// </summary>
    public string Type { get; set; } = "meleeChase";
    /// <summary>
    /// Playerに気付いて近づき始める水平距離（m）を取得または設定する。
    /// </summary>
    public float AggroRange { get; set; } = 7.0f;
    /// <summary>
    /// Playerへ近づく速度（m/s）を取得または設定する。
    /// </summary>
    public float ApproachSpeed { get; set; } = 1.8f;
    /// <summary>
    /// 攻撃を始める水平距離（m）を取得または設定する。
    /// </summary>
    public float AttackRange { get; set; } = 2.4f;
    /// <summary>
    /// 攻撃の後に次の攻撃を始めるまでの最短秒数を取得または設定する。
    /// </summary>
    public float AttackInterval { get; set; } = 1.6f;
    /// <summary>
    /// 近づくのをやめる距離の、攻撃距離に対する割合（0〜1）を取得または設定する。
    /// </summary>
    public float StopFactor { get; set; } = 0.8f;
    /// <summary>
    /// Playerに気付いている間の旋回速度（度/秒）を取得または設定する。
    /// </summary>
    public float AwareTurnSpeed { get; set; } = 270.0f;
    /// <summary>
    /// Playerに気付いていない間の旋回速度（度/秒）を取得または設定する。
    /// </summary>
    public float UnawareTurnSpeed { get; set; } = 90.0f;

}
