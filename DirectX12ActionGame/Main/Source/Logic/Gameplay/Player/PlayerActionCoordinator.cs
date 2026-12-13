using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃・回避・ジャンプ・スキルの開始条件とコンボ終了を調整する。
/// </summary>
internal sealed class PlayerActionCoordinator {

    /// <summary>
    /// 行動調整に必要な機能だけを保持する。
    /// </summary>
    private readonly PlayerActionContext _context;

    /// <summary>
    /// 開始した攻撃の通し番号を取得する。
    /// </summary>
    internal int AttackSerial { get; private set; }
    /// <summary>
    /// 行動の契約に接続する。
    /// </summary>
    /// <param name="context">行動の条件・遷移・空中足場をまとめた実行部品</param>
    internal PlayerActionCoordinator(PlayerActionContext context) {

        _context = context;

    }

    /// <summary>
    /// 再開待ちと空中コンボ権を確認して、通常または強攻撃の先行入力を処理する。
    /// </summary>
    /// <returns>攻撃を開始した場合はtrue</returns>
    public bool TryBufferedAttack() {

        if (_context.Airborne.Active && _context.Airborne.ComboUsed && !_context.Airborne.ComboActive) {

            return false;

        }

        // 地上の最終段はCancel窓で通常攻撃へ移れる。空中は1ジャンプ1コンボの制限を維持する。
        if (_context.Combo.IsFinal) {

            if (_context.CurrentState is not PlayerState { AllowsFinalComboContinuation: true } || _context.Airborne.Active || !_context.Input.AttackBuffer.IsPending) {

                return false;

            }

            _context.Combo.Finish();

        }

        if (!_context.Combo.CanContinue) {

            return false;

        }

        // 強攻撃の待ち中に強と通常の入力が重なっても、通常攻撃は妨げない。
        bool heavy = _context.Input.HeavyBuffer.IsPending && _context.Combo.CanBegin(heavy: true);
        if (!(heavy ? _context.Input.HeavyBuffer.TryConsume() : _context.Input.AttackBuffer.TryConsume())) {

            return false;

        }

        return StartNextAttack(heavy);

    }
    /// <summary>
    /// 許可された種類の先行入力を、指定された優先順で1つだけ開始する。
    /// </summary>
    /// <param name="choices">今回の行動で許可する入力の種類と優先順</param>
    /// <returns>いずれかの行動を開始した場合はtrue。呼び出し元の状態はそこで処理をやめる</returns>
    public bool TryStartBufferedAction(PlayerActionChoices choices) {

        // 回避を先に判定する行動（予備動作中の操作など）と、ジャンプを先に判定する行動で順序を分ける。
        if (choices.DodgeFirst) {

            if (TryStartDodgeFromInput(choices) || TryStartJumpFromInput(choices)) {

                return true;

            }

        }
        else if (TryStartJumpFromInput(choices) || TryStartDodgeFromInput(choices)) {

            return true;

        }

        if (choices.Skill && _context.Input.ConsumeSkill() && TryUseSkill()) {

            return true;

        }

        return choices.AllowsAttack && TryBufferedAttack();

    }
    /// <summary>
    /// 地上の猶予時間または未使用の二段目を確認してジャンプする。
    /// </summary>
    /// <returns>ジャンプを開始した場合はtrue</returns>
    public bool TryJump() {

        bool first = _context.Airborne.JumpCount == 0 && (_context.Motor.IsGrounded || _context.Airborne.SinceGrounded <= _context.Profile.Jump.CoyoteSeconds);
        if (_context.Airborne.PlatformActive || (!first && (!_context.Airborne.Active || _context.Airborne.JumpCount >= PlayerAirborne.MaximumJumpCount))) {

            return false;

        }

        _context.Airborne.BeginJump(first);
        if (first) {

            // 地上からの踏み切りは、慣性の速さを体の正面へ向けて空中へ引き継ぐ。
            _context.AimHorizontalVelocityForward();

        }
        else {

            _context.Motor.Launch(_context.Profile.Jump.DoubleJumpVelocity);

        }

        _context.ChangeState(_context.States.Create<PlayerAirState, AirArguments>(new(first ? AirPhase.Takeoff : AirPhase.Double)));
        return true;

    }
    /// <summary>
    /// 足場終了後もジャンプの履歴を保って落下する空中状態へ切り替え、その状態を返す。
    /// </summary>
    /// <returns>切り替えた落下の空中状態</returns>
    public PlayerAirState BeginFall() {

        _context.Airborne.BeginFall();
        PlayerAirState fall = _context.States.Create<PlayerAirState, AirArguments>(new(AirPhase.Air));
        _context.ChangeState(fall);
        return fall;

    }
    /// <summary>
    /// 落下の空中状態へ切り替え、同じFrameで1回更新する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public void BeginFallAndTick(float deltaSeconds) => BeginFall().Tick(_context.StateContext, deltaSeconds);
    /// <summary>
    /// 地上か空中かに合わせて行動終了後の状態へ戻る。
    /// </summary>
    public void ReturnToMovement() {

        if (_context.Airborne.Active || !_context.Motor.IsGrounded) {

            BeginFall();

        }
        else {

            _context.ChangeState(_context.LocomotionState);

        }

    }
    /// <summary>
    /// スタミナを消費して、入力方向（入力がなければ今向いている方向）へ回避する。回避中の向きと方向は開始時に固定する。 空中ではジャンプごとの回数が残っている時だけ回避でき、足場の上で高さを保つ。
    /// </summary>
    /// <returns>回数とスタミナが足りて回避を始めた場合はtrue</returns>
    public bool StartDodge() {

        // 空中ではジャンプごとの回数が残っている時だけ回避できる。回数もスタミナも、回避できると決まってから消費する。
        bool airDodge = _context.Airborne.Active;
        if (airDodge && !_context.Airborne.CanDodge(_context.Profile.Jump.AirDodgesPerJump)) {

            return false;

        }

        if (!_context.Stamina.TryConsumeDodge()) {

            return false;

        }

        if (airDodge) {

            // 空中攻撃と同じ足場の上に立ち、重力を止めて高さを保つ。足場は回避が終わる時（落下への移行）に消える。
            _context.Airborne.TryBeginDodge(_context.Profile.Jump.AirDodgesPerJump);
            ShowAirPlatform();

        }

        Vector3 direction = _context.MoveInput.LengthSquared() > PlayerThresholds.MoveIntentSquared ? Vector3.Normalize(_context.MoveInput) : _context.Forward;
        _context.Combo.Finish();
        _context.ChangeState(_context.States.Create<DodgeState, DodgeArguments>(new(_context.DodgeTimeline, direction)));
        _context.Input.OnDodgeStarted();
        return true;

    }
    /// <summary>
    /// 現在の属性のスキル状態へ切り替える。専用Clipと発動時刻は各状態が管理する。 空中では、_context.Profileの allowInAir がtrueのスキルだけ使える。空中の紅炎は状態を切り替えず、その場ですぐ爆発させる。
    /// </summary>
    /// <returns>状態を切り替えた場合はtrue。呼び出し元の状態はそこで処理をやめる</returns>
    public bool TryUseSkill() {

        PlayerSkill skill = _context.Skills.Current(_context.Element);
        if ((_context.Airborne.Active && !skill.AllowInAir) || !skill.CanUse) {

            return false;

        }

        IState<PlayerStateLifetime>? state = skill.CreateActionState();
        if (state is null) {

            skill.Activate();
            return false;

        }

        _context.ChangeState(state);
        return true;

    }
    /// <summary>
    /// 状態の変更を要求する。
    /// </summary>
    /// <param name="next">次の状態</param>
    public void ChangeState(IState<PlayerStateLifetime> next) => _context.ChangeState(next);
    /// <summary>
    /// 地上移動状態へ切り替える。
    /// </summary>
    public void EnterLocomotion() => _context.ChangeState(_context.LocomotionState);
    /// <summary>
    /// 地上移動状態を同じFrameで更新する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public void TickLocomotion(float deltaSeconds) => _context.LocomotionState.Tick(_context.StateContext, deltaSeconds);

    /// <summary>
    /// _context.Comboの指定段を始める。近距離照準の属性は近くの敵、射撃の属性はLock-on中の敵か正面の円錐内の敵へ向く。
    /// </summary>
    /// <param name="heavy">強攻撃として扱うか</param>
    /// <returns>攻撃を始めた場合はtrue。空中で新しいコンボを始められなかった場合はfalse</returns>
    internal bool StartNextAttack(bool heavy) {

        if (_context.Airborne.Active && !_context.Airborne.ComboActive) {

            // 新しいコンボは未使用の時だけ開始する。回避の足場があっても使用済みなら開始しない。
            if (!_context.Airborne.TryBeginCombo()) {

                return false;

            }

            _context.StopHorizontalMotion();
            ShowAirPlatform();

        }

        ActionTimeline[] timelines = heavy ? _context.HeavyTimelines : _context.ComboTimelines;
        int comboIndex = _context.Combo.Begin(heavy, timelines.Length);
        AttackSerial++;
        AttackArguments arguments = new(timelines[comboIndex], comboIndex, FindAttackTarget());
        _context.ChangeState(heavy ? _context.States.Create<HeavyAttackState, AttackArguments>(arguments) : _context.States.Create<AttackState, AttackArguments>(arguments));
        return true;

    }
    /// <summary>
    /// 今の体の向きで、攻撃の妖精が向かう相手を選ぶ。射撃の属性はLock-on中の敵か正面の円錐内の敵、近距離照準の属性は近くの敵。
    /// </summary>
    /// <returns>狙う相手。いなければnull</returns>
    internal Character? FindAttackTarget() {

        ElementDefinition settings = _context.ElementSettings;
        return settings.AimRange > 0.0f ? _context.LockOn.FindShotTarget(candidates: _context.Targets,
            origin: _context.Position, forward: _context.Forward, range: settings.AimRange,
            coneDegrees: settings.AimConeDegrees) : _context.LockOn.FindAttackTarget(_context.Targets,
            _context.Position, _context.MoveInput.LengthSquared() > PlayerThresholds.MoveIntentSquared ? _context.MoveInput : _context.Forward);

    }
    /// <summary>
    /// 足元に白い足場を出し、縦速度を0にして重力を止める。空中攻撃と空中回避で共通に使う。
    /// </summary>
    internal void ShowAirPlatform() {

        _context.Motor.Launch(0.0f);
        _context.Motor.SuspendGravity = true;
        _context.Platform?.Show(_context.Position - Vector3.UnitY * _context.Profile.Jump.PlatformDepth);

    }
    /// <summary>
    /// 足場を消して重力を再開する。空中コンボの使用権は戻さない。
    /// </summary>
    internal void EndAirPlatform() => _context.EndAirPlatform();

    /// <summary>
    /// 許可されていれば入力の回避を試し、開始できたかを返す。
    /// </summary>
    /// <param name="choices">今回の行動で許可する入力の種類</param>
    /// <returns>回避を開始した場合はtrue</returns>
    private bool TryStartDodgeFromInput(PlayerActionChoices choices) => choices.AllowsDodge && _context.Input.ConsumeDodge() && StartDodge();
    /// <summary>
    /// 許可されていれば入力のジャンプを試し、開始できたかを返す。
    /// </summary>
    /// <param name="choices">今回の行動で許可する入力の種類</param>
    /// <returns>ジャンプを開始した場合はtrue</returns>
    private bool TryStartJumpFromInput(PlayerActionChoices choices) => choices.Jump && _context.Input.ConsumeJump() && TryJump();

}
