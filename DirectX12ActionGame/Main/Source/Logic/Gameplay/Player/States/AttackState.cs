using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常攻撃1段の不変引数と、その段専用の命中受付を持つ。
/// </summary>
internal class AttackState : TimelineActionState {

    /// <summary>
    /// PlayerAttackActionsの依存を保持する。
    /// </summary>
    protected readonly PlayerAttackActions _attack;
    /// <summary>
    /// 攻撃の途中で向きを操作する部品を保持する。
    /// </summary>
    private readonly PlayerAttackSteering _steering;
    /// <summary>
    /// BeginActionで作った攻撃の計算結果をまとめて保持する。派生の溜めが差し替える。
    /// </summary>
    protected SessionBound? _bound;
    /// <summary>
    /// BeginAction後の攻撃の計算結果を取得する。開始前に触れた場合は原因の分かる例外にする。
    /// </summary>
    protected SessionBound Bound => _bound ?? throw new InvalidOperationException("攻撃の開始前に使用した。");

    /// <summary>
    /// 攻撃の段数を保持する。
    /// </summary>
    private readonly int _comboIndex;
    /// <summary>
    /// この段の命中演出受付を保持する。
    /// </summary>
    private PlayerAttackFeedback _hitFeedback = new(false);
    /// <summary>
    /// この段を始めた時点の属性の基準速度を保持する。
    /// </summary>
    private float _elementRate;
    /// <summary>
    /// 途中で向きを操作した後に狙う相手を保持する。操作するまでは開始時の相手。
    /// </summary>
    private Character? _aimTarget;
    /// <summary>
    /// この段の途中で向きを操作したかを保持する。
    /// </summary>
    private bool _steered;

    /// <summary>
    /// 現在の通常攻撃段の表示名を取得する。
    /// </summary>
    public override string DisplayName => Presentation.DisplayName.Replace("{0}", (_comboIndex + 1).ToString());

    /// <summary>
    /// 今の向きで狙う相手を取得する。
    /// </summary>
    protected Character? AimTarget => _aimTarget;
    /// <summary>
    /// この段の途中で向きを操作したかを取得する。
    /// </summary>
    protected bool Steered => _steered;
    /// <summary>
    /// 強攻撃の派生状態かを取得する。
    /// </summary>
    protected virtual bool IsHeavy => false;

    /// <summary>
    /// 通常攻撃と強攻撃を、実際に実行する攻撃の分類から練習へ伝える。
    /// </summary>
    internal override PlayerTrainingTraits TrainingTraits => new(NormalAttack: !IsHeavy, HeavyAttack: IsHeavy, ComboAttack: true);
    /// <summary>
    /// 攻撃中は取消窓でスキルへ移れることを取得する。
    /// </summary>
    internal override bool AllowsSkillCancel => true;
    /// <summary>
    /// 攻撃の移動窓は、開始時の固定方向ではなく現在の向きに沿って進むことを取得する。
    /// </summary>
    internal override bool MovesAlongFacing => true;
    /// <summary>
    /// 最終段の後でも、攻撃の先行入力で続きを出せることを取得する。
    /// </summary>
    internal override bool AllowsFinalComboContinuation => true;

    /// <summary>
    /// 検証済みの依存と段の情報を、このAttackStateへ固定する。
    /// </summary>
    /// <param name="dependencies">Timeline行動の依存、段の番号、攻撃条件の部品</param>
    protected AttackState(AttackDependencies dependencies) : base(dependencies.Timeline) {

        _attack = dependencies.Attack;
        _steering = dependencies.Steering;
        _aimTarget = dependencies.Timeline.Target;
        _comboIndex = dependencies.ComboIndex;

    }
    /// <summary>
    /// 属性の基準速度を保持し、一時的な速度上昇だけを現在値で重ねる。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <returns>倍率</returns>
    protected override float PlaybackRate(PlayerStateLifetime owner) => (_elementRate > 0.0f ? _elementRate : _attack.AttackSpeed) * _attack.SpeedMultiplier;
    /// <summary>
    /// 対象へ開始時の向きを合わせる。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected override void FaceOnEnter(PlayerStateLifetime owner) => _motion.FaceToward(_target);
    /// <summary>
    /// この段だけの通し番号と受付を保持する。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected override void BeginAction(PlayerStateLifetime owner) {

        _bound = new SessionBound { Session = _attack.CreateSession(heavy: IsHeavy) };
        _elementRate = _attack.AttackSpeed;
        _hitFeedback = new PlayerAttackFeedback(IsHeavy);

    }
    /// <summary>
    /// 移動入力があれば体の向きを回し、妖精が向かう相手を今の向きで選び直す。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name="actionDelta">Hit Stopと時間倍率を適用した行動の秒数</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>このFrameの時間窓の進め方</returns>
    protected override TimelineFrame BeforeAdvance(PlayerStateLifetime owner, float actionDelta, ref float deltaSeconds) {

        if (_steering.Turn(actionDelta)) {

            _steered = true;
            _aimTarget = _actions.FindAttackTarget();

        }

        return TimelineFrame.Advance;

    }
    /// <summary>
    /// Timelineのイベントを実行する。攻撃の妖精のDamageが入った時は、その段の攻撃が当たったものとしてスキルへ伝える。
    /// </summary>
    /// <param name="owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name="timelineEvent">実行する時刻付きイベント定義</param>
    protected override void Dispatch(PlayerStateLifetime owner, TimelineEvent timelineEvent) {

        // 満タンで離した強攻撃かどうかは発射時に確定し、妖精が後から当たっても変えない。
        AttackSession session = Bound.Session;
        bool heavy = IsHeavy;
        float effectScale = session.EffectScale;
        PlayerAttackFeedback feedback = _hitFeedback;
        ActionTimeline timeline = _timelineDefinition;
        Func<Character, Vector3, bool> onFairyHit = (target, attackDirection) => {

            if (feedback.TryCountHit()) {

                _attack.RegisterAttackHit(session, heavy, target);

            }
            // 以前の段が遅れて当たっても、その段の命中イベントを相手ごとに1回だけ出す。
            if (feedback.TryPresentTimelineEvents(target)) {

                foreach (TimelineEvent hitEvent in timeline.HitEvents) {

                    _events.Dispatch(new TimelineDispatch() { TimelineEvent = hitEvent, Target = target,
                        OnFairyHit = null, EffectScale = effectScale, AttackDirection = attackDirection });

                }

            }

            if (!feedback.TryPresent(target)) {

                return false;

            }

            _attack.PlayElementHitEffects(session: session, target: target, effectScale: effectScale,
                attackDirection: attackDirection, heavy: heavy);
            return true;

        };
        _events.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = AimTarget,
            OnFairyHit = onFairyHit, EffectScale = effectScale, Impact = session.Impact, Session = session });

    }

    /// <summary>
    /// AttackStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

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
        /// 攻撃の途中で向きを操作する部品を保持する。
        /// </summary>
        private PlayerAttackSteering? _steering;
        /// <summary>
        /// 今回のコンボ段の0始まりIndexを保持する。
        /// </summary>
        private int _comboIndex;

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
        /// 属性と溜めを固定した攻撃条件を作る契約を指定する。
        /// </summary>
        /// <param name="value">属性と溜めを固定した攻撃条件を作る契約</param>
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
        /// 不足項目をまとめて検証し、AttackStateを作る。
        /// </summary>
        /// <returns>検証済みのAttackState</returns>
        public AttackState Build() {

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
            BuilderValidation.RequireFlag(missing, nameof(ComboIndex), _hasComboIndex);
            BuilderValidation.ThrowIfMissing("AttackState.Builder", missing);
            return new AttackState(ToAttackDependencies());

        }
        /// <summary>
        /// 検証済みの値を、AttackStateと派生Stateが受け取る依存へ詰め直す。
        /// </summary>
        /// <returns>段の依存と攻撃条件</returns>
        internal AttackDependencies ToAttackDependencies() => new(new TimelineActionDependencies() { Timeline = Timeline,
            Target = _target, Direction = Vector3.Zero, Animation = Animation, TimelinePlayer = TimelinePlayer,
            Motion = Motion, Actions = Actions, Events = Events, Input = Input, Presentation = Presentation }, ComboIndex, Attack, Steering);

        /// <summary>
        /// AttackStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name="states">生成関数と表示設定の登録先</param>
        /// <param name="parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<AttackState, AttackArguments>(arguments => new Builder()
                .WithTimeline(arguments.Timeline)
                .WithComboIndex(arguments.ComboIndex)
                .WithTarget(arguments.Target)
                .WithAnimation(parts.Animator)
                .WithTimelinePlayer(parts.ActionTimelinePlayer)
                .WithMotion(parts.Motion)
                .WithActions(parts.ActionCoordinator)
                .WithEvents(parts.TimelineEventDispatcher)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<AttackState>())
                .WithAttack(parts.AttackActions)
                .WithSteering(parts.AttackSteering)
                .Build());

        }

    }

    /// <summary>
    /// BeginActionで作った攻撃の計算結果をまとめる。
    /// </summary>
    protected sealed class SessionBound {

        /// <summary>
        /// この段の攻撃の計算結果を取得する。
        /// </summary>
        internal required AttackSession Session { get; init; }

    }

}

/// <summary>
/// 攻撃の段が開始時に固定する依存。Timeline行動の依存に、段の番号と攻撃条件を加える。
/// </summary>
/// <param name="Timeline">Timeline行動の共通の依存と開始値</param>
/// <param name="ComboIndex">コンボ段の0始まりIndex</param>
/// <param name="Attack">属性と溜めを固定した攻撃条件を作る契約</param>
/// <param name="Steering">攻撃の途中で向きを操作する部品</param>
internal sealed record AttackDependencies(TimelineActionDependencies Timeline, int ComboIndex, PlayerAttackActions Attack, PlayerAttackSteering Steering);
