using System.Numerics;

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
    /// 溜め中と解放中の表情を参照する。構えと溜めはProfileのvariantsで区別する。
    /// </summary>
    public override string ExpressionKey => Presentation.For(ChargeVariant).Expression;

    /// <summary>
    /// 強攻撃であることを取得する。
    /// </summary>
    protected override bool IsHeavy => true;
    /// <summary>
    /// 溜めの保持中は、Animationの速度を構えの停止に任せて時間倍率へ合わせない。
    /// </summary>
    protected override bool AnimationSpeedFrozen => _charge.Phase == HeavyChargePhase.Hold;

    /// <summary>
    /// 溜めの段階に対応するProfileのvariant名を取得する。ないものは既定の表示を使う。
    /// </summary>
    private string ChargeVariant => _charge.Phase switch {

        HeavyChargePhase.WindUp => PlayerKeys.Variant.WindUp,
        HeavyChargePhase.Hold => PlayerKeys.Variant.Hold,
        _ => string.Empty

    };
    /// <summary>
    /// 検証済みの依存を、このHeavyAttackStateへ固定する。
    /// </summary>
    /// <param name="builder">必須項目を確認した構築設定</param>
    private HeavyAttackState(Builder builder) : base(builder.ToAttackDependencies()) {

        _chargeSettings = builder.ChargeSettings;
        _chargeVisuals = builder.ChargeVisuals;
        _targeting = builder.Targeting;

    }

    /// <summary>
    /// この状態の溜めとTimelineを終了する。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

        _charge.End();
        _chargeVisuals.EndHeavyChargeVisual();
        base.Exit(owner);

    }

    /// <summary>
    /// 構えから溜める準備をする。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected override void BeginAction(PlayerStateLifetime owner) {

        base.BeginAction(owner);
        _charge.Begin(_input.IsHeavyHeld);

    }
    /// <summary>
    /// 構え・保持・解放をTimelineの進行前に処理する。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name="actionDelta">Hit Stopと時間倍率を適用した行動の秒数</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>このFrameの時間窓の進め方</returns>
    protected override TimelineFrame BeforeAdvance(PlayerStateLifetime owner, float actionDelta, ref float deltaSeconds) {

        base.BeforeAdvance(owner, actionDelta, ref deltaSeconds);
        ActionTimelinePlayer player = _timelinePlayer;
        PlayerHeavyChargeSettings settings = _chargeSettings;
        if (_charge.Phase == HeavyChargePhase.Idle) {

            return TimelineFrame.Advance;

        }

        _charge.Advance(actionDelta);
        bool held = _input.IsHeavyHeld;
        if (_charge.Phase == HeavyChargePhase.Hold) {

            if (_charge.TryAnnounceFull(Bound.Session.HeavyChargeFullSeconds)) {

                _chargeVisuals.PlayHeavyChargeFull(Bound.Session.HeavyChargeFullEffect);

            }

            if (_actions.TryStartBufferedAction(PlayerActionChoices.DodgeOnly(player))) {

                return TimelineFrame.Stop;

            }

            if (held) {

                HoldInPlace(owner);
                return TimelineFrame.Stop;

            }

            ReleaseCharge(owner, settings);
            return TimelineFrame.Advance;

        }

        if (!held) {

            _charge.End();
            return TimelineFrame.Advance;

        }

        // 構えの終わりを今のFrame内に含むなら、その時刻で止めて保持へ入る。
        float remaining = settings.HoldTime - player.Time;
        if (deltaSeconds >= remaining) {

            deltaSeconds = MathF.Max(remaining, 0.0f);
            return TimelineFrame.AdvanceToHold;

        }

        return TimelineFrame.Advance;

    }
    /// <summary>
    /// 構えへ到達した時だけAnimationとTimelineを保持する。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name="reachedHold">このFrameの進行で構えの保持へ入ったか</param>
    /// <returns>残りの取消処理を止めるか</returns>
    protected override bool AfterAdvance(PlayerStateLifetime owner, bool reachedHold) {

        if (!reachedHold) {

            return false;

        }

        _charge.EnterHold();
        _animation.SetSpeed(0.0f);
        _chargeVisuals.BeginHeavyChargeVisual(Bound.Session.HeavyChargeEffect);
        return true;

    }

    /// <summary>
    /// 溜めている間、その場で止まったままLock-on中の敵（いなければ攻撃の向き先）を向く。途中で向きを操作したら、その向きのまま待つ。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    private void HoldInPlace(PlayerStateLifetime owner) => _motion.FaceToward(_targeting.LockOnTarget?.Character ?? (Steered ? null : AimTarget));
    /// <summary>
    /// 溜めを終え、止めていたAnimationを再開する。満タンなら強攻撃を大きくする。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name="settings">読み込み時に検証した行動または描画の設定</param>
    private void ReleaseCharge(PlayerStateLifetime owner, PlayerHeavyChargeSettings settings) {

        _bound = new SessionBound { Session = Bound.Session.WithFullCharge(full: _charge.IsFull(Bound.Session.HeavyChargeFullSeconds),
            charge: settings) };
        _charge.End();
        _chargeVisuals.EndHeavyChargeVisual();
        _animation.SetSpeed(_timelineDefinition.AnimationSpeed * _rate);
        // 満タンの通知とは別に、実際に放つ瞬間にも演出を出す。回避取消や満タン前の解放では出さない。
        if (Bound.Session.IsFull) {

            foreach (TimelineEvent releaseEvent in settings.ReleaseEvents) {

                _events.Dispatch(new TimelineDispatch() { TimelineEvent = releaseEvent, Target = AimTarget });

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
        /// 今回のコンボ段の0始まりIndexを保持する。
        /// </summary>
        private int _comboIndex;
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
        /// 攻撃の途中で向きを操作する部品を保持する。
        /// </summary>
        private PlayerAttackSteering? _steering;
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
        /// 行動の時刻とイベントを管理するTimelineを取得する。
        /// </summary>
        internal ActionTimeline Timeline => BuilderValidation.Required(_timeline, nameof(Timeline));
        /// <summary>
        /// 今回のコンボ段の0始まりIndexを取得する。
        /// </summary>
        internal int ComboIndex => _comboIndex;
        /// <summary>
        /// 今回の行動が狙う相手を取得する。
        /// </summary>
        internal Character? Target => _target;
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを取得する。
        /// </summary>
        internal ActionTimelinePlayer TimelinePlayer => BuilderValidation.Required(_timelinePlayer, nameof(TimelinePlayer));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を取得する。
        /// </summary>
        internal TimelineEventDispatcher Events => BuilderValidation.Required(_events, nameof(Events));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));
        /// <summary>
        /// 属性と溜めを固定した攻撃条件を作る契約を取得する。
        /// </summary>
        internal PlayerAttackActions Attack => BuilderValidation.Required(_attack, nameof(Attack));
        /// <summary>
        /// 攻撃の途中で向きを操作する部品を取得する。
        /// </summary>
        internal PlayerAttackSteering Steering => BuilderValidation.Required(_steering, nameof(Steering));
        /// <summary>
        /// 最大溜めの時間・倍率・演出設定を取得する。
        /// </summary>
        internal PlayerHeavyChargeSettings ChargeSettings => BuilderValidation.Required(_chargeSettings, nameof(ChargeSettings));
        /// <summary>
        /// 溜め段階に応じた妖精とParticleの表示契約を取得する。
        /// </summary>
        internal PlayerHeavyChargeVisuals ChargeVisuals => BuilderValidation.Required(_chargeVisuals, nameof(ChargeVisuals));
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を取得する。
        /// </summary>
        internal PlayerTargeting Targeting => BuilderValidation.Required(_targeting, nameof(Targeting));

        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name="value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimeline(ActionTimeline value) {

            _timeline = value;
            return this;

        }
        /// <summary>
        /// 今回のコンボ段の0始まりIndexを指定する。
        /// </summary>
        /// <param name="value">今回のコンボ段の0始まりIndex</param>
        /// <returns>このBuilder</returns>
        public Builder WithComboIndex(int value) {

            _comboIndex = value;
            _hasComboIndex = true;
            return this;

        }
        /// <summary>
        /// 今回の行動が狙う相手を指定する。
        /// </summary>
        /// <param name="value">今回の行動が狙う相手</param>
        /// <returns>このBuilder</returns>
        public Builder WithTarget(Character? value) {

            _target = value;
            return this;

        }
        /// <summary>
        /// Clipを再生するAnimation契約を指定する。
        /// </summary>
        /// <param name="value">Clipを再生するAnimation契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimation(PlayerAnimator value) {

            _animation = value;
            return this;

        }
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name="value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimelinePlayer(ActionTimelinePlayer value) {

            _timelinePlayer = value;
            return this;

        }
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を指定する。
        /// </summary>
        /// <param name="value">位置・向き・速度を扱う移動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithMotion(PlayerMotion value) {

            _motion = value;
            return this;

        }
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を指定する。
        /// </summary>
        /// <param name="value">入力意図を状態遷移へ変換する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
            return this;

        }
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name="value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithEvents(TimelineEventDispatcher value) {

            _events = value;
            return this;

        }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name="value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(PlayerInputReader value) {

            _input = value;
            return this;

        }
        /// <summary>
        /// 表示名・表情または描画部品の所有者を指定する。
        /// </summary>
        /// <param name="value">表示名・表情または描画部品の所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithPresentation(PlayerStatePresentation value) {

            _presentation = value;
            return this;

        }
        /// <summary>
        /// 属性と溜めを固定した攻撃条件を指定する。
        /// </summary>
        /// <param name="value">属性と溜めを固定した攻撃条件</param>
        /// <returns>このBuilder</returns>
        public Builder WithAttack(PlayerAttackActions value) {

            _attack = value;
            return this;

        }
        /// <summary>
        /// 攻撃の途中で向きを操作する部品を指定する。
        /// </summary>
        /// <param name="value">攻撃の途中で向きを操作する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSteering(PlayerAttackSteering value) {

            _steering = value;
            return this;

        }
        /// <summary>
        /// 最大溜めの時間・倍率・演出設定を指定する。
        /// </summary>
        /// <param name="value">最大溜めの時間・倍率・演出設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithChargeSettings(PlayerHeavyChargeSettings value) {

            _chargeSettings = value;
            return this;

        }
        /// <summary>
        /// 溜め段階に応じた妖精とParticleの表示契約を指定する。
        /// </summary>
        /// <param name="value">溜め段階に応じた妖精とParticleの表示契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithChargeVisuals(PlayerHeavyChargeVisuals value) {

            _chargeVisuals = value;
            return this;

        }
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を指定する。
        /// </summary>
        /// <param name="value">射程内の相手とLock-onを解決する照準契約</param>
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
            BuilderValidation.RequireValue(missing, nameof(Timeline), _timeline);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(TimelinePlayer), _timelinePlayer);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Events), _events);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.RequireValue(missing, nameof(Attack), _attack);
            BuilderValidation.RequireValue(missing, nameof(Steering), _steering);
            BuilderValidation.RequireValue(missing, nameof(ChargeSettings), _chargeSettings);
            BuilderValidation.RequireValue(missing, nameof(ChargeVisuals), _chargeVisuals);
            BuilderValidation.RequireValue(missing, nameof(Targeting), _targeting);
            BuilderValidation.RequireFlag(missing, nameof(ComboIndex), _hasComboIndex);
            BuilderValidation.ThrowIfMissing("HeavyAttackState.Builder", missing);
            return new HeavyAttackState(this);

        }
        /// <summary>
        /// 段の共通の依存と攻撃条件を、AttackStateへ渡す形に詰め直す。
        /// </summary>
        /// <returns>段の依存と攻撃条件</returns>
        internal AttackDependencies ToAttackDependencies() => new(new TimelineActionDependencies() { Timeline = Timeline,
            Target = _target, Direction = Vector3.Zero, Animation = Animation, TimelinePlayer = TimelinePlayer,
            Motion = Motion, Actions = Actions, Events = Events, Input = Input, Presentation = Presentation }, ComboIndex, Attack, Steering);

        /// <summary>
        /// HeavyAttackStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name="states">生成関数と表示設定の登録先</param>
        /// <param name="parts">登録時だけ参照する解決済み実行部品</param>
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
                .WithSteering(parts.AttackSteering)
                .WithChargeSettings(parts.HeavyChargeSettings)
                .WithChargeVisuals(parts.HeavyChargeVisuals)
                .WithTargeting(parts.Targeting)
                .Build());

        }

    }

}
