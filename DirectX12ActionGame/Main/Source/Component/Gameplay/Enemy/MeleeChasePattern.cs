using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の既存の接近・単発近接攻撃をStrategyとして保持する。
/// </summary>
internal sealed class MeleeChasePattern : IAttackPattern {

    /// <summary>
    /// 必要な移動と遷移の送り先を保持する。
    /// </summary>
    private readonly TrainingEnemyController _owner;
    /// <summary>
    /// 攻撃間隔の残り秒を保持する。
    /// </summary>
    private float _cooldown;

    /// <summary>
    /// 気付いているかを取得する。
    /// </summary>
    public bool IsAware { get; private set; }
    /// <summary>
    /// 気付きに応じた行動名を取得する。
    /// </summary>
    public string DisplayName => IsAware ? "Chase" : "Idle";

    /// <summary>
    /// 既存の距離・旋回・接近・攻撃条件を進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(float deltaSeconds) {

        TrainingEnemyController owner = _owner;
        Character? target = owner.Target;
        if (target is null || !target.IsAlive) {

            return;

        }

        _cooldown -= deltaSeconds;
        Vector3 toTarget = target.Position - owner.Position;
        toTarget.Y = 0.0f;
        float distance = toTarget.Length();
        // 気付く距離の外では向き直るだけで待ち、Playerが近づいてから追いかけ始める。
        IsAware = distance <= owner.AggroRange;
        owner.Motor.Face(toTarget, (IsAware ? owner.AwareTurnSpeed : owner.UnawareTurnSpeed) * deltaSeconds);
        if (!IsAware) {

            return;

        }

        float stopDistance = owner.AttackRange * owner.StopFactor;
        if (distance > stopDistance) {

            float step = MathF.Min(owner.ApproachSpeed * deltaSeconds, distance - stopDistance);
            owner.Motor.MoveHorizontal(toTarget / distance * step);

        }

        if (_cooldown <= 0.0f && distance <= owner.AttackRange) {

            owner.ChangeState(owner.AttackState);

        }

    }

    /// <summary>
    /// 既存の攻撃間隔から接近を開始する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    internal MeleeChasePattern(TrainingEnemyController owner) {

        _owner = owner;
        _cooldown = owner.AttackInterval;

    }

}
