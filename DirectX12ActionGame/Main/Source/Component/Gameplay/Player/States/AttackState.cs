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
    /// この段の発射情報を保持する。
    /// </summary>
    protected AttackSession Session = null!;

    /// <summary>
    /// 攻撃の段数を保持する。
    /// </summary>
    private readonly int _comboIndex;
    /// <summary>
    /// この段の命中演出受付を保持する。
    /// </summary>
    private PlayerAttackFeedback _hitFeedback = new(false);

    /// <summary>
    /// 攻撃の表情の参照キーを取得する。
    /// </summary>
    public override string ExpressionKey => Presentation.Expression;
    /// <summary>
    /// 現在の通常攻撃段の表示名を取得する。
    /// </summary>
    public override string DisplayName => Presentation.DisplayName.Replace("{0}", (_comboIndex + 1).ToString());

    /// <summary>
    /// 強攻撃の派生状態かを取得する。
    /// </summary>
    protected virtual bool IsHeavy => false;

    /// <summary>
    /// 攻撃Stateであることを取得する。
    /// </summary>
    internal override bool IsAttack => true;

    /// <summary>
    /// 属性ごとの攻撃速度を開始時に固定する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>倍率</returns>
    protected override float PlaybackRate(PlayerStateLifetime owner) => _attack.AttackSpeedFor(IsHeavy);
    /// <summary>
    /// 対象へ開始時の向きを合わせる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected override void FaceOnEnter(PlayerStateLifetime owner) {

        if (Target is not null) {

            _motion.Motor.FaceImmediately(Target.Position - _motion.Position);

        }

    }
    /// <summary>
    /// この段だけの通し番号と受付を保持する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected override void BeginAction(PlayerStateLifetime owner) {

        Session = _attack.CreateSession(heavy: IsHeavy);
        _hitFeedback = new PlayerAttackFeedback(IsHeavy);

    }
    /// <summary>
    /// Timelineのイベントを実行する。攻撃の妖精のDamageが入った時は、その段の攻撃が当たったものとしてスキルへ伝える。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    protected override void Dispatch(PlayerStateLifetime owner, TimelineEvent timelineEvent) {

        // 満タンで離した強攻撃かどうかは発射時に確定し、妖精が後から当たっても変えない。
        AttackSession session = Session;
        bool heavy = IsHeavy;
        float effectScale = session.EffectScale;
        PlayerAttackFeedback feedback = _hitFeedback;
        ActionTimeline timeline = TimelineDefinition;
        Func<Character, Vector3, bool>? onFairyHit = IsAttack ? (target, attackDirection) => {

            if (feedback.TryCountHit()) {

                _attack.RegisterAttackHit(session, heavy, target);

            }
            // 以前の段が遅れて当たっても、その段の命中イベントを相手ごとに1回だけ出す。
            if (feedback.TryPresentTimelineEvents(target)) {

                foreach (TimelineEvent hitEvent in timeline.HitEvents) {

                    _events!.Dispatch(new TimelineDispatch() { TimelineEvent = hitEvent, Target = target, OnFairyHit = null, EffectScale = effectScale, AttackDirection = attackDirection });

                }

            }

            if (!feedback.TryPresent(target)) {

                return false;

            }

            _attack.PlayElementHitEffects(session: session, target: target, effectScale: effectScale, attackDirection: attackDirection, heavy: heavy);
            return true;

        } : null;
        _events!.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = Target, OnFairyHit = onFairyHit, EffectScale = effectScale, Impact = session.Impact, Session = session });

    }
    /// <summary>
    /// 検証済みBuilderの値を、このAttackStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    protected AttackState(Builder builder) : base(new TimelineActionState.Builder().WithTimeline(builder.Timeline).WithTarget(builder.Target).WithDirection(Vector3.Zero).WithAnimation(builder.Animation).WithTimelinePlayer(builder.TimelinePlayer).WithMotion(builder.Motion).WithActions(builder.Actions).WithEvents(builder.Events).WithInput(builder.Input).WithPresentation(builder.Presentation).Validate()) {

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
        _attack = attack;
        _comboIndex = comboIndex;

    }

    /// <summary>
    /// AttackStateの依存と開始設定を名前付きで組み立てる。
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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのAttackState</returns>
        public AttackState Build() => new(Validate());

        /// <summary>
        /// AttackStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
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
                .Build());

        }
        /// <summary>
        /// 派生Stateの構築でも不足項目を同じ規則で検証する。
        /// </summary>
        /// <returns>検証済み構築値</returns>
        internal Builder Validate() {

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

            if (!_hasComboIndex) {

                missing.Add(nameof(ComboIndex));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("AttackState.Builder missing: " + string.Join(", ", missing));

            }

            return this;

        }

    }

}
