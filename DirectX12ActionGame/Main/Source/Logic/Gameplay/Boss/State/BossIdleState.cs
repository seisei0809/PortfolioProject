namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の間の待機。攻撃の後は短く構え、次の攻撃を選び、開始の条件がそろったら攻撃へ進む。
/// どう動いて攻撃の位置へ着くか（歩く・飛ぶ）は、ボスの動き方（BossLocomotion）へ任せる。
/// </summary>
internal sealed class BossIdleState : IBossState {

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
    /// 選んだ攻撃を始められないまま待った秒数と、その攻撃を保持する。
    /// </summary>
    private (float Seconds, BossAttackSettings? Attack) _startWait;
    /// <summary>
    /// 待機に入った時のボスの動き方を保持する。表示名に使う。
    /// </summary>
    private BossLocomotion? _locomotion;

    /// <summary>
    /// 動き方の表示名（歩くボスはIdle / Approach）を取得する。
    /// </summary>
    public string DisplayName => _locomotion?.DisplayName ?? "Idle";

    /// <summary>
    /// 選んで出す時を待っている攻撃のIDを取得する。無ければ空。開発用の表示に使う。
    /// </summary>
    internal string PendingAttack => _pending?.Id ?? string.Empty;
    /// <summary>
    /// 攻撃の後の構えの残り秒数を取得する。開発用の表示に使う。
    /// </summary>
    internal float RecoverySeconds => Math.Max(_recovery, 0.0f);

    /// <summary>
    /// 構える時間を受け取り、動き方の表示を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _recovery = owner.NextRecovery;
        owner.NextRecovery = 0.0f;
        _pending = _opening;
        _startWait = default;
        _locomotion = owner.Locomotion;
        _locomotion.Begin(owner);

    }
    /// <summary>
    /// 構えが終わったら次の攻撃を選び、開始の条件がそろうまで動き方に従って動く。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        BossLocomotion locomotion = owner.Locomotion;
        if (!owner.Target.IsAlive) {

            locomotion.Hold(owner, deltaSeconds);
            return;

        }

        // Playerが遠くに居続けている間は、構えの残りを待たずに間合いを詰める。
        if (_recovery > 0.0f && owner.Selector.FarStayExceeded) {

            _recovery = 0.0f;

        }

        if (_recovery > 0.0f) {

            _recovery -= deltaSeconds;
            locomotion.Hold(owner, deltaSeconds);
            return;

        }

        float distance = owner.DistanceToTarget;
        // 静止中は向きを変えない。動き出す段階になってから、動き方に従ってPlayerへ向く。
        locomotion.Face(owner, deltaSeconds);
        // 拘束された後は、選び済みの移動が前提の攻撃を選び直す。
        bool restricted = owner.IsMovementRestricted;
        if (restricted && _opening?.UsableWhileHeld() == false) {

            locomotion.Hold(owner, deltaSeconds);
            return;

        }

        if (restricted && _pending?.UsableWhileHeld() == false) {

            _pending = null;

        }

        // 姿勢や足場、相手の位置が変わった後は、その条件で出せない選び済みの攻撃を選び直す。
        if (_opening is null && _pending is not null && (!_pending.AllowsStance(locomotion.Stance) || !owner.Selector.CanSelect(_pending))) {

            _pending = null;

        }

        System.Numerics.Vector3 toTarget = GameMath.Flat(owner.Target.Position - owner.Position);
        float angle = toTarget.LengthSquared() > 1.0e-4f ? GameMath.RadiansToDegrees(MathF.Acos(Math.Clamp(System.Numerics.Vector3.Dot(owner.Forward,
            System.Numerics.Vector3.Normalize(toTarget)), -1.0f, 1.0f))) : 0.0f;
        // 横や後ろを狙う攻撃を選んだ後に相手が正面へ回ったら、選び直す。
        if (_opening is null && _pending is not null && angle < _pending.MinStartAngle) {

            _pending = null;

        }

        _pending ??= owner.Selector.Choose(owner.StageIndex, distance, restricted, locomotion.Stance, angle);
        if (_pending is null) {

            locomotion.Approach(owner, deltaSeconds, distance, angle);
            return;

        }
        // 周りを回られて選んだ攻撃を始められないまま待ち続けたら、攻撃を始められる瞬間に、今の距離と角度で出せる攻撃へ選び直す。
        // 候補がなければ選んだ攻撃のまま動きを続ける。
        if (_opening is null && WaitedTooLong(owner, _pending, deltaSeconds) && locomotion.ReadyToAttack(owner) && !_pending.CanStartAt(distance, angle)
            && owner.Selector.Choose(owner.StageIndex, distance, restricted, locomotion.Stance, angle, fitNow: true) is BossAttackSettings fit) {

            _pending = fit;

        }
        if (_opening is not null && !owner.Selector.CanSelect(_opening)) {

            locomotion.Hold(owner, deltaSeconds);
            return;

        }
        if (!owner.Selector.CanStart(_pending.Id)) {

            locomotion.Hold(owner, deltaSeconds);
            return;

        }
        // 回数到達の予約は拘束が解けるまで待ち、通常抽選へ置き換えない。
        if (restricted && !_pending.UsableWhileHeld()) {

            locomotion.Hold(owner, deltaSeconds);
            return;

        }
        // 前方を狙う攻撃は、Playerが許容の角度に入るまで旋回を続けてから始める。動き方が攻撃してよい位置にいる時だけ始める。
        if (locomotion.ReadyToAttack(owner) && _pending.CanStartAt(distance, angle)) {

            if (_opening is not null) {

                owner.Selector.Record(_pending.Id);

            }

            _opening = null;
            locomotion.OnAttackStarted(owner);
            owner.AttackState.Prepare(owner, _pending);
            owner.ChangeState(owner.AttackState);
            return;

        }

        // 近づく時間には上限があり、超えたら間合いを詰める攻撃へ切り替える。
        if (_opening is null && owner.Selector.HasGapClosers && locomotion.ApproachSeconds >= owner.Profile.Selection.ApproachMaxSeconds) {

            _pending = owner.Selector.ChooseGapCloser(owner.StageIndex, distance, restricted);
            if (_pending is null || !owner.Selector.CanStart(_pending.Id)) {

                locomotion.Hold(owner, deltaSeconds);
                return;

            }
            owner.AttackState.Prepare(owner, _pending);
            owner.ChangeState(owner.AttackState);
            return;

        }

        locomotion.Approach(owner, deltaSeconds, distance, angle);

    }
    /// <summary>
    /// 選んだ攻撃を始められないまま待った時間を数え、選び直してよい時間に達したかを返す。選び直した攻撃からは数え直す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="pending">選んである攻撃</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <returns>待った時間が選び直す秒数に達していればtrue。選び直しを使わないボスは常にfalse</returns>
    private bool WaitedTooLong(BossController owner, BossAttackSettings pending, float deltaSeconds) {

        float limit = owner.Profile.Selection.ReselectSeconds;
        _startWait = _startWait.Attack == pending ? (_startWait.Seconds + deltaSeconds, pending) : (0.0f, pending);
        return limit > 0.0f && _startWait.Seconds >= limit;

    }
    /// <summary>
    /// 動き方へ待機の終了を通知する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        _locomotion?.End(owner);

    }

    /// <summary>
    /// 次の戦闘開始時の初手を予約する。nullで再戦時の予約を解除する。
    /// </summary>
    /// <param name="attack">最初に出す攻撃。解除する場合はnull</param>
    internal void PrepareOpening(BossAttackSettings? attack) => _opening = attack;

}
