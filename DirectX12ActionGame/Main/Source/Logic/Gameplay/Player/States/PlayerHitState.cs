using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾による硬直。攻撃元の反対側へ押し出され、被弾Timelineが終わると移動状態へ戻る。
/// </summary>
internal sealed class PlayerHitState : PlayerState {

    /// <summary>
    /// PlayerHitReactionSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerHitReactionSettings _hitSettings;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// ActionTimelineの依存を保持する。
    /// </summary>
    private readonly ActionTimeline _hitTimeline;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// ActionTimelinePlayerの依存を保持する。
    /// </summary>
    private readonly ActionTimelinePlayer _timelinePlayer;
    /// <summary>
    /// TimelineEventDispatcherの依存を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _events;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// 受けたDamageを保持する。
    /// </summary>
    private readonly DamageInfo _damage;
    /// <summary>
    /// 押し出しの経過秒数を保持する。
    /// </summary>
    private float _knockbackElapsed;

    /// <summary>
    /// 検証済みの依存と被弾情報を、このPlayerHitStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerHitState(Builder builder) : base(builder.Presentation) {

        _damage = builder.Damage;
        _hitSettings = builder.HitSettings;
        _motion = builder.Motion;
        _hitTimeline = builder.HitTimeline;
        _animation = builder.Animation;
        _timelinePlayer = builder.TimelinePlayer;
        _events = builder.Events;
        _input = builder.Input;
        _actions = builder.Actions;

    }

    /// <summary>
    /// 攻撃元へ向き直し、被弾Timelineを再生する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _knockbackElapsed = 0.0f;
        _motion.FaceToward(_damage.Source);
        ActionTimeline timeline = _hitTimeline;
        _animation.Play(new AnimationPlayback() { Clip = timeline.Animation, Loop = false, Restart = true,
            Speed = timeline.AnimationSpeed });
        _timelinePlayer.Start(timeline,
            timelineEvent => _events.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = _damage.Source }));

    }
    /// <summary>
    /// 押し出しとTimelineを進め、終われば移動状態へ戻る。回避で抜けられる時間窓があれば割り込む。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        // 押し出し距離を、残り時間の割合に比例して配分する（最初に大きく動き、止まる時は滑らかにする）。
        float knockbackSeconds = _hitSettings.KnockbackSeconds;
        if (_knockbackElapsed < knockbackSeconds) {

            float previous = _knockbackElapsed / knockbackSeconds;
            _knockbackElapsed = MathF.Min(knockbackSeconds, _knockbackElapsed + deltaSeconds);
            float current = _knockbackElapsed / knockbackSeconds;
            float travelled = EaseCurves.EaseOutQuadratic(current) - EaseCurves.EaseOutQuadratic(previous);
            _motion.Motor.MoveHorizontal(_damage.Knockback * travelled);

        }

        _timelinePlayer.Advance(deltaSeconds,
            timelineEvent => _events.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = _damage.Source }));
        if (_actions.TryStartBufferedAction(PlayerActionChoices.DodgeOnly(_timelinePlayer))) {

            return;

        }

        if (_timelinePlayer.IsFinished) {

            _actions.ReturnToMovement();

        }

    }
    /// <summary>
    /// Timelineを止める。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

        _timelinePlayer.Stop();

    }
    /// <summary>
    /// PlayerHitStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 受けた被弾の情報（攻撃元・押し出し量など）を保持する。
        /// </summary>
        private DamageInfo? _damage;
        /// <summary>
        /// 被弾時の押し出し・減衰・復帰の設定を保持する。
        /// </summary>
        private PlayerHitReactionSettings? _hitSettings;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 被弾Clipと取消窓のTimelineを保持する。
        /// </summary>
        private ActionTimeline? _hitTimeline;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// Timelineの再生時刻と有効窓を管理する再生口を保持する。
        /// </summary>
        private ActionTimelinePlayer? _timelinePlayer;
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        private TimelineEventDispatcher? _events;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;

        /// <summary>
        /// 受けた被弾の情報を取得する。
        /// </summary>
        internal DamageInfo Damage => BuilderValidation.RequiredValue(_damage, nameof(Damage));
        /// <summary>
        /// 被弾時の押し出し・減衰・復帰の設定を取得する。
        /// </summary>
        internal PlayerHitReactionSettings HitSettings => BuilderValidation.Required(_hitSettings, nameof(HitSettings));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 被弾Clipと取消窓のTimelineを取得する。
        /// </summary>
        internal ActionTimeline HitTimeline => BuilderValidation.Required(_hitTimeline, nameof(HitTimeline));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを取得する。
        /// </summary>
        internal ActionTimelinePlayer TimelinePlayer => BuilderValidation.Required(_timelinePlayer, nameof(TimelinePlayer));
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を取得する。
        /// </summary>
        internal TimelineEventDispatcher Events => BuilderValidation.Required(_events, nameof(Events));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

        /// <summary>
        /// 受けた被弾の情報を指定する。
        /// </summary>
        /// <param name = "value">受けた被弾の情報</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamage(DamageInfo value) {

            _damage = value;
            return this;

        }
        /// <summary>
        /// 被弾時の押し出し・減衰・復帰の設定を指定する。
        /// </summary>
        /// <param name = "value">被弾時の押し出し・減衰・復帰の設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithHitSettings(PlayerHitReactionSettings value) {

            _hitSettings = value;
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
        /// 被弾Clipと取消窓のTimelineを指定する。
        /// </summary>
        /// <param name = "value">被弾Clipと取消窓のTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithHitTimeline(ActionTimeline value) {

            _hitTimeline = value;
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
        /// 入力を検査して状態遷移を要求する行動契約を指定する。
        /// </summary>
        /// <param name = "value">入力を検査して状態遷移を要求する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerHitState</returns>
        public PlayerHitState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(Damage), _damage);
            BuilderValidation.RequireValue(missing, nameof(HitSettings), _hitSettings);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(HitTimeline), _hitTimeline);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(TimelinePlayer), _timelinePlayer);
            BuilderValidation.RequireValue(missing, nameof(Events), _events);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerHitState.Builder", missing);
            return new PlayerHitState(this);

        }

        /// <summary>
        /// PlayerHitStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerHitState, HitArguments>(arguments => new Builder()
                .WithDamage(arguments.Damage)
                .WithHitSettings(parts.HitReactionSettings)
                .WithMotion(parts.Motion)
                .WithHitTimeline(arguments.HitTimeline)
                .WithAnimation(parts.Animator)
                .WithTimelinePlayer(parts.ActionTimelinePlayer)
                .WithEvents(parts.TimelineEventDispatcher)
                .WithInput(parts.InputReader)
                .WithActions(parts.ActionCoordinator)
                .WithPresentation(states.Presentation<PlayerHitState>())
                .Build());

        }

    }

}
