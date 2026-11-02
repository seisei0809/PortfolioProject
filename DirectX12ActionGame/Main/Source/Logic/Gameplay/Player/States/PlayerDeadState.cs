using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPが尽きた状態。操作を受け付けず、再戦でResetされるまで留まる。
/// </summary>
internal sealed class PlayerDeadState : PlayerState {

    /// <summary>
    /// PlayerAnimationSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerAnimationSettings _animationSettings;
    /// <summary>
    /// PlayerTargetingの依存を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// 死亡Clipが終了したかを保持する。
    /// </summary>
    private bool _finished;

    /// <summary>
    /// 死亡Clipが終わった後だけProfileの終了後の表情を使い、それ以外は既定の表情を使う。
    /// </summary>
    public override string ExpressionKey => Presentation.For(_finished ? PlayerKeys.Variant.Finished : string.Empty).Expression;

    /// <summary>
    /// 検証済みの依存を、このPlayerDeadStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerDeadState(Builder builder) : base(builder.Presentation) {

        _animationSettings = builder.AnimationSettings;
        _targeting = builder.Targeting;
        _animation = builder.Animation;

    }

    /// <summary>
    /// 死亡Animationを再生し、Lock-onを解除する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _finished = false;
        _targeting.Clear();
        _animation.Play(new AnimationPlayback() { Clip = _animationSettings.Death, Loop = false, Restart = true });

    }
    /// <summary>
    /// 死亡Clipの再生が終わったかを確認し、表情の切り替えに使う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        _finished = _animation.IsFinished;

    }
    /// <summary>
    /// 後始末はない。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

    }
    /// <summary>
    /// PlayerDeadStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を保持する。
        /// </summary>
        private PlayerAnimationSettings? _animationSettings;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;

        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を取得する。
        /// </summary>
        internal PlayerAnimationSettings AnimationSettings => BuilderValidation.Required(_animationSettings, nameof(AnimationSettings));
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を取得する。
        /// </summary>
        internal PlayerTargeting Targeting => BuilderValidation.Required(_targeting, nameof(Targeting));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を指定する。
        /// </summary>
        /// <param name = "value">Idle・Walk・Sprint・死亡Clipの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimationSettings(PlayerAnimationSettings value) {

            _animationSettings = value;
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
        /// Clipを再生するAnimation契約を指定する。
        /// </summary>
        /// <param name = "value">Clipを再生するAnimation契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimation(PlayerAnimator value) {

            _animation = value;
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
        /// <returns>検証済みのPlayerDeadState</returns>
        public PlayerDeadState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(AnimationSettings), _animationSettings);
            BuilderValidation.RequireValue(missing, nameof(Targeting), _targeting);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerDeadState.Builder", missing);
            return new PlayerDeadState(this);

        }

        /// <summary>
        /// PlayerDeadStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerDeadState, NoStateArguments>(arguments => new Builder()
                .WithAnimationSettings(parts.AnimationSettings)
                .WithTargeting(parts.Targeting)
                .WithAnimation(parts.Animator)
                .WithPresentation(states.Presentation<PlayerDeadState>())
                .Build());

        }

    }

}
