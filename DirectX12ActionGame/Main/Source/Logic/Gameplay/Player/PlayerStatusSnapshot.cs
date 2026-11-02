using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一つのFrameのHUD情報を不変の値として渡す。
/// </summary>
public sealed record PlayerStatusSnapshot {

    /// <summary>
    /// HealthCurrentの表示値を取得する。
    /// </summary>
    public float HealthCurrent { get; init; }
    /// <summary>
    /// HealthMaximumの表示値を取得する。
    /// </summary>
    public float HealthMaximum { get; init; }
    /// <summary>
    /// StaminaCurrentの表示値を取得する。
    /// </summary>
    public float StaminaCurrent { get; init; }
    /// <summary>
    /// StaminaMaximumの表示値を取得する。
    /// </summary>
    public float StaminaMaximum { get; init; }
    /// <summary>
    /// 現在の回避1回に必要なスタミナ量を取得する。
    /// </summary>
    public float DodgeStaminaCost { get; init; }
    /// <summary>
    /// 現在属性のスキルの充填割合（0から1）を取得する。スキルがなければ0。
    /// </summary>
    public float SkillGauge { get; init; }
    /// <summary>
    /// 現在の属性を識別するIDを取得する。
    /// </summary>
    public string ElementId { get; init; } = string.Empty;
    /// <summary>
    /// 現在属性の光の色（RGBA、Aは1）を取得する。
    /// </summary>
    public Vector4 ElementColor { get; init; }

}
