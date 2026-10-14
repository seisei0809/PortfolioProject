namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強攻撃の溜め・解放を通常攻撃の共通手順へ追加する。
/// </summary>
internal sealed class HeavyAttackState : AttackState {

    /// <summary>
    /// PlayerHeavyChargeSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerHeavyChargeSettings _chargeSettings;
    /// <summary>
    /// PlayerHeavyChargeVisualsの依存を保持する。
    /// </summary>
    private readonly PlayerHeavyChargeVisuals _chargeVisuals;
    /// <summary>
    /// PlayerTargetingの依存を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// 溜めの状態を保持する。
    /// </summary>
    private readonly PlayerHeavyCharge _charge = new();
    /// <summary>
    /// 構えへ到達したFrameかを保持する。
    /// </summary>
    private bool _enterHold;
    /// <summary>
    /// 最大溜め通知済みかを保持する。
    /// </summary>
    private bool _chargeFull;

    /// <summary>
    /// 溜め中と解放中の表情を参照する。
    /// </summary>
    public override string ExpressionKey => Presentation.For(_charge.Phase.ToString()).Expression;
    /// <summary>
    /// 溜めの状態をHUDに表示する。
    /// </summary>
    public override string? StatusText => IsCharging ? ChargeFull ? "強溜め 最大!" : "強溜め" : null;

    /// <summary>
    /// 強攻撃であることを取得する。
    /// </summary>
    protected override bool IsHeavy => true;

    /// <summary>
    /// 溜め中かを取得する。
    /// </summary>
    internal override bool IsCharging => _charge.Phase == HeavyChargePhase.Hold;
    /// <summary>
    /// 最大溜め通知済みかを取得する。
    /// </summary>
    internal override bool ChargeFull => _chargeFull;

    /// <summary>
    /// この状態の溜めとTimelineを終了する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public override void Exit(PlayerStateLifetime owner) {

        _charge.End();
        _chargeFull = false;
        _chargeVisuals.EndHeavyChargeVisual();
        base.Exit(owner);

    }

    /// <summary>
    /// 構えから溜める準備をする。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected override void BeginAction(PlayerStateLifetime owner) {

        base.BeginAction(owner);
        _charge.Begin(_input.IsHeavyHeld);

    }
    /// <summary>
    /// 構え・保持・解放をTimelineの進行前に処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "actionDelta">Hit Stopと時間倍率を適用した行動の秒数</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>進行を停止するか</returns>
    protected override bool BeforeAdvance(PlayerStateLifetime owner, float actionDelta, ref float deltaSeconds) {

        _enterHold = false;
        ActionTimelinePlayer player = _timelinePlayer;
        PlayerHeavyChargeSettings settings = _chargeSettings;
        if (_charge.Phase == HeavyChargePhase.Idle) {

            return false;

        }

        _charge.Advance(actionDelta);
        bool held = _input.IsHeavyHeld;
        if (_charge.Phase == HeavyChargePhase.Hold) {

            if (_charge.TryAnnounceFull(Session.HeavyChargeFullSeconds)) {

                _chargeFull = true;
                _chargeVisuals.PlayHeavyChargeFull(Session.HeavyChargeFullEffect);

            }

            if (player.CanCancelInto("dodge") && _input.ConsumeDodge() && _actions.StartDodge()) {

                return true;

            }

            if (held) {

                HoldInPlace(owner);
                return true;

            }

            ReleaseCharge(owner, settings);

        }
        else if (!held) {

            _charge.End();

        }
        else {

            float remaining = settings.HoldTime - player.Time;
            if (deltaSeconds >= remaining) {

                deltaSeconds = MathF.Max(remaining, 0.0f);
                _enterHold = true;

            }

        }

        return false;

    }
    /// <summary>
    /// 構えへ到達した時だけAnimationとTimelineを保持する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>残りの取消処理を止めるか</returns>
    protected override bool AfterAdvance(PlayerStateLifetime owner) {

        if (!_enterHold) {

            return false;

        }

        _charge.EnterHold();
        _animation!.SetSpeed(0.0f);
        _chargeVisuals.BeginHeavyChargeVisual(Session.HeavyChargeEffect);
        return true;

    }

    /// <summary>
    /// 検証済みBuilderの値を、このHeavyAttackStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private HeavyAttackState(Builder builder) : base(new AttackState.Builder().WithTimeline(builder.Timeline).WithComboIndex(builder.ComboIndex).WithTarget(builder.Target).WithAnimation(builder.Animation).WithTimelinePlayer(builder.TimelinePlayer).WithMotion(builder.Motion).WithActions(builder.Actions).WithEvents(builder.Events).WithInput(builder.Input).WithPresentation(builder.Presentation).WithAttack(builder.Attack).Validate()) {

        ActionTimeline timeline = builder.Timeline;
        int comboIndex = builder.ComboIndex;
        Character? target = builder.Target;
        PlayerAnimator animation = builder.Animation;
        ActionTimelinePlayer timelinePlayer = builder.TimelinePlayer;
        PlayerMotion motion = builder.Motion;
        PlayerActionCoordinator actions = builder.Actions;
        TimelineEventDispatcher events = builder.Events;
        PlayerInputReader input = builder.Input;
        PlayerStatePresentation presentation = builder.Presentation;
        PlayerAttackActions attack = builder.Attack;
        PlayerHeavyChargeSettings chargeSettings = builder.ChargeSettings;
        PlayerHeavyChargeVisuals chargeVisuals = builder.ChargeVisuals;
        PlayerTargeting targeting = builder.Targeting;
        _chargeSettings = chargeSettings;
        _chargeVisuals = chargeVisuals;
        _targeting = targeting;

    }
    /// <summary>
    /// 溜めている間、その場で止まったままLock-on中の敵（いなければ攻撃の向き先）を向く。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    private void HoldInPlace(PlayerStateLifetime owner) {

        Character? target = _targeting.LockOnTarget?.Character ?? Target;
        if (target is not null) {

            _motion.Motor.FaceImmediately(target.Position - _motion.Position);

        }

    }
    /// <summary>
    /// 溜めを終え、止めていたAnimationを再開する。満タンなら強攻撃を大きくする。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    private void ReleaseCharge(PlayerStateLifetime owner, PlayerHeavyChargeSettings settings) {

        Session = Session.WithFullCharge(full: _charge.IsFull(Session.HeavyChargeFullSeconds), charge: settings);
        _charge.End();
        _chargeVisuals.EndHeavyChargeVisual();
        _animation!.SetSpeed(TimelineDefinition.AnimationSpeed * Rate);
        // 満タンの通知とは別に、実際に放つ瞬間にも演出を出す。回避取消や満タン前の解放では出さない。
        if (Session.IsFull) {

            foreach (TimelineEvent releaseEvent in settings.ReleaseEvents) {

                _events!.Dispatch(new TimelineDispatch() { TimelineEvent = releaseEvent, Target = Target });

            }

        }

    }

    /// <summary>
    /// HeavyAttackStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public new sealed class Builder {

        /// <summary>
        /// 開始する行動のTimeline定義を保持する。
        /// </summary>
        private ActionTimeline? _timeline;
        /// <summary>
        /// ComboIndexを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasComboIndex;
        /// <summary>
        /// 今回の攻撃またはスキルの相手を保持する。
        /// </summary>
        private Character? _target;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// Timelineの再生時刻と有効窓を管理する再生口を保持する。
        /// </summary>
        private ActionTimelinePlayer? _timelinePlayer;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 検証するTimelineイベントの一覧を保持する。
        /// </summary>
        private TimelineEventDispatcher? _events;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;
        /// <summary>
        /// 属性と溜めを固定した攻撃条件を作る契約を保持する。
        /// </summary>
        private PlayerAttackActions? _attack;
        /// <summary>
        /// 最大溜めの時間・倍率・演出設定を保持する。
        /// </summary>
        private PlayerHeavyChargeSettings? _chargeSettings;
        /// <summary>
        /// 溜め段階に応じた妖精とParticleの表示契約を保持する。
        /// </summary>
        private PlayerHeavyChargeVisuals? _chargeVisuals;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;

        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを保持する。
        /// </summary>
        internal ActionTimeline Timeline => _timeline!;
        /// <summary>
        /// 今回のコンボ段の0始まりIndexを保持する。
        /// </summary>
        internal int ComboIndex { get; private set; }
        /// <summary>
        /// 今回の行動が狙う相手を保持する。
        /// </summary>
        internal Character? Target => _target!;
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを保持する。
        /// </summary>
        internal ActionTimelinePlayer TimelinePlayer => _timelinePlayer!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        internal TimelineEventDispatcher Events => _events!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// 表示名・表情または描画部品の所有者を保持する。
        /// </summary>
        internal PlayerStatePresentation Presentation => _presentation!;
        /// <summary>
        /// 属性と溜めを固定した攻撃条件を作る契約を保持する。
        /// </summary>
        internal PlayerAttackActions Attack => _attack!;
        /// <summary>
        /// 最大溜めの時間・倍率・演出設定を保持する。
        /// </summary>
        internal PlayerHeavyChargeSettings ChargeSettings => _chargeSettings!;
        /// <summary>
        /// 溜め段階に応じた妖精とParticleの表示契約を保持する。
        /// </summary>
        internal PlayerHeavyChargeVisuals ChargeVisuals => _chargeVisuals!;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => _targeting!;

        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name = "value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimeline(ActionTimeline value) {

            _timeline = value;
            return this;

        }
        /// <summary>
        /// 今回のコンボ段の0始まりIndexを指定する。
        /// </summary>
        /// <param name = "value">今回のコンボ段の0始まりIndex</param>
        /// <returns>このBuilder</returns>
        public Builder WithComboIndex(int value) {

            ComboIndex = value;
            _hasComboIndex = true;
            return this;

        }
        /// <summary>
        /// 今回の行動が狙う相手を指定する。
        /// </summary>
        /// <param name = "value">今回の行動が狙う相手</param>
        /// <returns>このBuilder</returns>
        public Builder WithTarget(Character? value) {

            _target = value;
            return this;

        }
        /// <summary>
        /// Clipを再生するAnimation契約を指定する。
        /// </summary>
        /// <param name = "value">Clipを再生するAnimation契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimation(PlayerAnimator value) {

            _animation = value;
            return this;

        }
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name = "value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimelinePlayer(ActionTimelinePlayer value) {

            _timelinePlayer = value;
            return this;

        }
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を指定する。
        /// </summary>
        /// <param name = "value">位置・向き・速度を扱う移動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithMotion(PlayerMotion value) {

            _motion = value;
            return this;

        }
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を指定する。
        /// </summary>
        /// <param name = "value">入力意図を状態遷移へ変換する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
            return this;

        }
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name = "value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithEvents(TimelineEventDispatcher value) {

            _events = value;
            return this;

        }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name = "value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(PlayerInputReader value) {

            _input = value;
            return this;

        }
        /// <summary>
        /// 表示名・表情または描画部品の所有者を指定する。
        /// </summary>
        /// <param name = "value">表示名・表情または描画部品の所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithPresentation(PlayerStatePresentation value) {

            _presentation = value;
            return this;

        }
        /// <summary>
        /// 属性と溜めを固定した攻撃条件を作る契約を指定する。
        /// </summary>
        /// <param name = "value">属性と溜めを固定した攻撃条件を作る契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithAttack(PlayerAttackActions value) {

            _attack = value;
            return this;

        }
        /// <summary>
        /// 最大溜めの時間・倍率・演出設定を指定する。
        /// </summary>
        /// <param name = "value">最大溜めの時間・倍率・演出設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithChargeSettings(PlayerHeavyChargeSettings value) {

            _chargeSettings = value;
            return this;

        }
        /// <summary>
        /// 溜め段階に応じた妖精とParticleの表示契約を指定する。
        /// </summary>
        /// <param name = "value">溜め段階に応じた妖精とParticleの表示契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithChargeVisuals(PlayerHeavyChargeVisuals value) {

            _chargeVisuals = value;
            return this;

        }
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を指定する。
        /// </summary>
        /// <param name = "value">射程内の相手とLock-onを解決する照準契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithTargeting(PlayerTargeting value) {

            _targeting = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのHeavyAttackState</returns>
        public HeavyAttackState Build() {

            List<string> missing = [];
            if (_timeline is null) {

                missing.Add(nameof(Timeline));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_timelinePlayer is null) {

                missing.Add(nameof(TimelinePlayer));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_events is null) {

                missing.Add(nameof(Events));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (_attack is null) {

                missing.Add(nameof(Attack));

            }

            if (_chargeSettings is null) {

                missing.Add(nameof(ChargeSettings));

            }

            if (_chargeVisuals is null) {

                missing.Add(nameof(ChargeVisuals));

            }

            if (_targeting is null) {

                missing.Add(nameof(Targeting));

            }

            if (!_hasComboIndex) {

                missing.Add(nameof(ComboIndex));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("HeavyAttackState.Builder missing: " + string.Join(", ", missing));

            }

            return new HeavyAttackState(this);

        }

        /// <summary>
        /// HeavyAttackStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<HeavyAttackState, AttackArguments>(arguments => new Builder()
                .WithTimeline(arguments.Timeline)
                .WithComboIndex(arguments.ComboIndex)
                .WithTarget(arguments.Target)
                .WithAnimation(parts.Animator)
                .WithTimelinePlayer(parts.ActionTimelinePlayer)
                .WithMotion(parts.Motion)
                .WithActions(parts.ActionCoordinator)
                .WithEvents(parts.TimelineEventDispatcher)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<HeavyAttackState>())
                .WithAttack(parts.AttackActions)
                .WithChargeSettings(parts.HeavyChargeSettings)
                .WithChargeVisuals(parts.HeavyChargeVisuals)
                .WithTargeting(parts.Targeting)
                .Build());

        }

    }

}
