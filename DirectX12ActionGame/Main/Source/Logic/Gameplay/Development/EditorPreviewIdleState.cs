using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 自動抽選を行わず、指定のClipを再生して待つ調整用の状態。
/// </summary>
internal sealed class EditorPreviewIdleState : IBossState {

    /// <summary>
    /// 待機時のClipを保持する。
    /// </summary>
    private readonly string clip;
    /// <summary>
    /// 空中に留まる状態かを保持する。
    /// </summary>
    private readonly bool airborne;
    /// <summary>
    /// 表示用の状態名を取得する。
    /// </summary>
    public string DisplayName => "調整待機";
    /// <summary>
    /// 鑑賞中は被弾してもClipを切り替えない。
    /// </summary>
    public bool ReactsToDamage => false;

    /// <summary>
    /// 待機時に再生するClipと接地状態を受け取る。
    /// </summary>
    /// <param name="clip">待機時に再生するClip名</param>
    /// <param name="airborne">重力を止めて空中に留まるか</param>
    internal EditorPreviewIdleState(string clip, bool airborne) {

        this.clip = clip;
        this.airborne = airborne;

    }

    /// <summary>
    /// 予告と攻撃を片付け、待機Clipを始める。
    /// </summary>
    /// <param name="owner">状態を利用するボス</param>
    public void Enter(BossController owner) {

        owner.SuspendGravity = airborne;
        owner.Animator.Play(new AnimationPlayback { Clip = clip, Loop = true, Restart = true });

    }

    /// <summary>
    /// 自動行動の時間を進めず、その場で待つ。
    /// </summary>
    /// <param name="owner">状態を利用するボス</param>
    /// <param name="deltaSeconds">今回のFrameで経過した秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

    }

    /// <summary>
    /// 次の状態が重力の適用を選べるように戻す。
    /// </summary>
    /// <param name="owner">状態を利用するボス</param>
    public void Exit(BossController owner) => owner.SuspendGravity = false;

}
