using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の間の待機と接近。攻撃の後は短く構え、次の攻撃を選び、攻撃の開始距離まで鈍足で歩いて近づく。
/// </summary>
internal sealed class BossIdleState : IBossState {

    /// <summary>
    /// 歩き出す前に正面から外れていてもよい角度の上限（度）。
    /// </summary>
    private const float WalkAngleLimit = 60.0f;
    /// <summary>
    /// 動かず構える残り秒数を保持する。
    /// </summary>
    private float _recovery;
    /// <summary>
    /// 次に出す攻撃を保持する。選ぶまではnull。
    /// </summary>
    private BossAttackSettings? _pending;
    /// <summary>
    /// ボーダー突破後、最初に必ず出す攻撃を保持する。拘束中は実行できるまで待つ。
    /// </summary>
    private BossAttackSettings? _opening;
    /// <summary>
    /// 歩いているかを保持する。
    /// </summary>
    private bool _walking;
    /// <summary>
    /// 攻撃の開始距離まで歩いて近づいた累計の秒数を保持する。
    /// </summary>
    private float _approachSeconds;

    /// <summary>
    /// 待機か接近かの表示名を取得する。
    /// </summary>
    public string DisplayName => _walking ? "Approach" : "Idle";
    /// <summary>
    /// 構える時間を受け取り、待機のAnimationを始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _recovery = owner.NextRecovery;
        owner.NextRecovery = 0.0f;
        _pending = _opening;
        _walking = false;
        _approachSeconds = 0.0f;
        PlayClip(owner, owner.Profile.Model.IdleClip, 1.0f);

    }
    /// <summary>
    /// 構えが終わったら次の攻撃を選び、開始距離に入るまで歩いて近づく。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        BossMovementSettings movement = owner.Profile.Movement;
        if (!owner.Target.IsAlive) {

            SetWalking(owner, false);
            return;

        }

        // Playerが遠くに居続けている間は、構えの残りを待たずに間合いを詰める。
        if (_recovery > 0.0f && owner.Selector.FarStayExceeded) {

            _recovery = 0.0f;

        }

        if (_recovery > 0.0f) {

            _recovery -= deltaSeconds;
            SetWalking(owner, false);
            return;

        }

        float distance = owner.DistanceToTarget;
        // 静止中は向きを変えない。動き出す段階になってから、攻撃用の速い旋回でPlayerへ向く。
        owner.FaceTarget(movement.AttackTurnSpeed * deltaSeconds);
        // 拘束された後は、選び済みの移動が前提の攻撃を選び直す。
        bool restricted = owner.IsMovementRestricted;
        if (restricted && _opening?.RequiresFreeMovement == true) {

            SetWalking(owner, false);
            return;

        }

        if (restricted && _pending?.RequiresFreeMovement == true) {

            _pending = null;

        }

        _pending ??= owner.Selector.Choose(owner.StageIndex, distance, restricted);
        // 回数到達の予約は拘束が解けるまで待ち、通常抽選へ置き換えない。
        if (restricted && _pending.RequiresFreeMovement) {

            SetWalking(owner, false);
            return;

        }
        System.Numerics.Vector3 toTarget = GameMath.Flat(owner.Target.Position - owner.Position);
        float angle = toTarget.LengthSquared() > 1.0e-4f ? GameMath.RadiansToDegrees(MathF.Acos(Math.Clamp(System.Numerics.Vector3.Dot(owner.Forward,
            System.Numerics.Vector3.Normalize(toTarget)), -1.0f, 1.0f))) : 0.0f;
        // 前方を狙う攻撃は、Playerが許容の角度に入るまで旋回を続けてから始める。
        if (distance <= _pending.StartRange && angle <= _pending.MaxStartAngle) {

            if (_opening is not null) {

                owner.Selector.Record(_pending.Id);

            }

            _opening = null;
            owner.AttackState.Prepare(owner, _pending);
            owner.ChangeState(owner.AttackState);
            return;

        }

        // 歩いて近づく時間には上限があり、超えたら歩かずに間合いを詰める攻撃へ切り替える。
        if (_opening is null && _approachSeconds >= owner.Profile.Selection.ApproachMaxSeconds) {

            _pending = owner.Selector.ChooseGapCloser(owner.StageIndex, distance, restricted);
            owner.AttackState.Prepare(owner, _pending);
            owner.ChangeState(owner.AttackState);
            return;

        }

        // 正面を向き切るまでは歩かず、旋回だけを続ける。
        bool canWalk = angle <= WalkAngleLimit && distance > movement.StopDistance;
        SetWalking(owner, canWalk);
        if (canWalk) {

            _approachSeconds += deltaSeconds;

            float step = MathF.Min(owner.Phase.WalkSpeed * deltaSeconds, distance - movement.StopDistance);
            owner.Motor.MoveHorizontal(owner.Forward * step);

        }

    }
    /// <summary>
    /// 後始末はない。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

    }

    /// <summary>
    /// 次の戦闘開始時の初手を予約する。nullで再戦時の予約を解除する。
    /// </summary>
    /// <param name="attack">最初に出す攻撃。解除する場合はnull</param>
    internal void PrepareOpening(BossAttackSettings? attack) => _opening = attack;

    /// <summary>
    /// 歩きと待機のAnimationを切り替える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="walking">歩くか</param>
    private void SetWalking(BossController owner, bool walking) {

        if (walking == _walking) {

            return;

        }

        _walking = walking;
        float speed = walking ? owner.Phase.WalkSpeed / owner.Profile.Movement.WalkClipSpeed : 1.0f;
        PlayClip(owner, walking ? owner.Profile.Model.WalkClip : owner.Profile.Model.IdleClip, speed);

    }
    /// <summary>
    /// 繰り返すClipを再生する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="clip">Clip名</param>
    /// <param name="speed">再生倍率</param>
    private static void PlayClip(BossController owner, string clip,
        float speed) => owner.Animator.Play(new AnimationPlayback() { Clip = clip, Restart = false, Loop = true, Speed = speed });

}
