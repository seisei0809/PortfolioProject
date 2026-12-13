namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// State登録時だけ使う、解決済み実行部品の型付き集合。
/// </summary>
internal sealed record PlayerStateServices {

    /// <summary>
    /// Clipの再生・停止・速度を同期するAnimation部品を保持する。
    /// </summary>
    internal required PlayerAnimator Animator { get; init; }
    /// <summary>
    /// 時刻・イベント・取消窓を進めるTimeline再生部品を保持する。
    /// </summary>
    internal required ActionTimelinePlayer ActionTimelinePlayer { get; init; }
    /// <summary>
    /// World位置・Yaw・速度を扱う移動契約を保持する。
    /// </summary>
    internal required PlayerMotion Motion { get; init; }
    /// <summary>
    /// コンボ・回避・ジャンプ・スキルの開始条件を調停する部品を保持する。
    /// </summary>
    internal required PlayerActionCoordinator ActionCoordinator { get; init; }
    /// <summary>
    /// typeに対応するHandlerへイベントを渡す実行窓口を保持する。
    /// </summary>
    internal required TimelineEventDispatcher TimelineEventDispatcher { get; init; }
    /// <summary>
    /// 先行入力と長押しを保持する入力部品を保持する。
    /// </summary>
    internal required PlayerInputReader InputReader { get; init; }
    /// <summary>
    /// 発射情報の固定と段ごとの命中通知を受け持つ部品を保持する。
    /// </summary>
    internal required PlayerAttackActions AttackActions { get; init; }
    /// <summary>
    /// 攻撃の途中で向きを操作する部品を取得または設定する。
    /// </summary>
    internal required PlayerAttackSteering AttackSteering { get; init; }
    /// <summary>
    /// 強攻撃の構え時間・最大溜め・倍率の設定を保持する。
    /// </summary>
    internal required PlayerHeavyChargeSettings HeavyChargeSettings { get; init; }
    /// <summary>
    /// 溜め中の描画と最大溜めの演出を受け持つ部品を保持する。
    /// </summary>
    internal required PlayerHeavyChargeVisuals HeavyChargeVisuals { get; init; }
    /// <summary>
    /// 射程内の相手とLock-onを解決する照準契約を保持する。
    /// </summary>
    internal required PlayerTargeting Targeting { get; init; }
    /// <summary>
    /// 上昇・落下・空中回数とClipの設定を保持する。
    /// </summary>
    internal required PlayerJumpSettings JumpSettings { get; init; }
    /// <summary>
    /// 地上の移動速度と旋回速度の設定を保持する。
    /// </summary>
    internal required PlayerMovementSettings MovementSettings { get; init; }
    /// <summary>
    /// Idle・Walk・Sprint・死亡Clipの設定を保持する。
    /// </summary>
    internal required PlayerAnimationSettings AnimationSettings { get; init; }
    /// <summary>
    /// 被弾時の怯み時間と吹き飛ばしの設定を保持する。
    /// </summary>
    internal required PlayerHitReactionSettings HitReactionSettings { get; init; }
    /// <summary>
    /// ジャンプごとの空中コンボ・回避の使用履歴を保持する。
    /// </summary>
    internal required PlayerAirborne Airborne { get; init; }
    /// <summary>
    /// 回避と継続するスキルで使うスタミナを保持する。
    /// </summary>
    internal required PlayerStamina Stamina { get; init; }

}
