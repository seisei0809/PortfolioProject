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
    /// 攻撃の予兆として見た目を強調する。
    /// </summary>
    Telegraph,
    /// <summary>
    /// 攻撃の後の大きな隙として、受けるDamageを増やす。ボスの斧が地面に刺さっている間などに使う。
    /// </summary>
    Opening,
    /// <summary>
    /// アニメーションを止めて構えを保つ溜め。ボスは隙と同じ色に光るが、受けるDamageは増えない。
    /// </summary>
    Hold

}

