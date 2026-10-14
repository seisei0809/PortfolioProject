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
    /// ElementNameの表示値を取得する。
    /// </summary>
    public string ElementName { get; init; } = string.Empty;
    /// <summary>
    /// SkillStatusの表示値を取得する。
    /// </summary>
    public string SkillStatus { get; init; } = string.Empty;
    /// <summary>
    /// StateNameの表示値を取得する。
    /// </summary>
    public string StateName { get; init; } = string.Empty;
    /// <summary>
    /// JustDodgeRemainingの表示値を取得する。
    /// </summary>
    public float JustDodgeRemaining { get; init; }
    /// <summary>
    /// HeavyCooldownRemainingの表示値を取得する。
    /// </summary>
    public float HeavyCooldownRemaining { get; init; }

}
