using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 合図のClipを再生し、指定時刻に1回だけ効果を発動して、終了時刻で移動へ戻る属性スキルの共通手順。回避で中断できる。
/// </summary>
internal abstract class TimedSkillActionState : PlayerState {

    /// <summary>
    /// 入力を検査して状態遷移を要求する行動契約を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// 現在Clipの再生と速度を操作する契約を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// 移動意図と先行入力を読み取る契約を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// 行動の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 発動時刻を処理済みかを保持する。連続Frameでの二重発動を防ぐ。
    /// </summary>
    private bool _triggered;

    /// <summary>
    /// スキル中であることを取得する。
    /// </summary>
    public override bool IsSkill => true;

    /// <summary>
    /// 再生するClipの名前を取得する。
    /// </summary>
    protected abstract string ClipName { get; }
    /// <summary>
    /// 発動する経過秒数を取得する。
    /// </summary>
    protected abstract float TriggerSeconds { get; }
    /// <summary>
    /// 移動へ戻る経過秒数を取得する。
    /// </summary>
    protected abstract float EndSeconds { get; }
    /// <summary>
    /// 行動の依存と表示設定を保持する。
    /// </summary>
    /// <param name = "actions">入力を検査して状態遷移を要求する行動契約</param>
    /// <param name = "animation">Clipを再生するAnimation契約</param>
    /// <param name = "input">移動意図と先行入力を読み取る契約</param>
    /// <param name = "presentation">Profileで定義した表示名・表情・優先度</param>
    protected TimedSkillActionState(PlayerActionCoordinator actions, PlayerAnimator animation, PlayerInputReader input,
        PlayerStatePresentation presentation) : base(presentation) {

        _actions = actions;
        _animation = animation;
        _input = input;

    }

    /// <summary>
    /// 経過時間を0へ戻し、準備してからClipを先頭から再生する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        _triggered = false;
        BeginCast();
        _animation.Play(new AnimationPlayback() { Clip = ClipName, Loop = false, Restart = true });

    }
    /// <summary>
    /// 回避による中断、発動時刻の一度だけの効果、終了時刻の移動への復帰を処理する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        if (_actions.TryStartBufferedAction(PlayerActionChoices.DodgeOnly(null))) {

            return;

        }

        _elapsed += deltaSeconds;
        if (!_triggered && _elapsed >= TriggerSeconds) {

            _triggered = true;
            OnRelease();

        }

        if (_elapsed >= EndSeconds) {

            _actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 後始末はない。派生Stateが必要な場合だけ上書きする。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

    }

    /// <summary>
    /// 発動前の準備として、狙う向きへ体を向ける。
    /// </summary>
    protected abstract void BeginCast();
    /// <summary>
    /// 発動時刻に一度だけ、スキルの効果を出す。
    /// </summary>
    protected abstract void OnRelease();

}
