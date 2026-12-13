namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timeline上の時間窓が表す効果の種類。
/// </summary>
public enum TimelineWindowType {

    /// <summary>
    /// 攻撃判定を有効にする。
    /// </summary>
    Hit,
    /// <summary>
    /// 論理Forward、またはTargetへ向けて移動する。
    /// </summary>
    Move,
    /// <summary>
    /// Damageを受けない。
    /// </summary>
    Invincible,
    /// <summary>
    /// Damageは受けるが、被弾で行動を中断しない。
    /// </summary>
    SuperArmor,
    /// <summary>
    /// 指定した行動への割り込みを許可する。
    /// </summary>
    Cancel,
    /// <summary>
    /// Targetの方向へ旋回する。
    /// </summary>
    FaceTarget,
    /// <summary>
    /// アニメーションを止めて構えを保つ溜め。
    /// </summary>
    Hold,
    /// <summary>
    /// 武器を振っている区間。武器の残像を出す。
    /// </summary>
    WeaponTrail

}

