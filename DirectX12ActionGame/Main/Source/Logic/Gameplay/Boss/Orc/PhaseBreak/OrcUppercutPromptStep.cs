using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 膝つき終了時の顎を基準に接近先を固定し、攻撃の入力を待つ。
/// </summary>
internal sealed class OrcUppercutPromptStep : OrcPhaseBreakStep {

    /// <summary>
    /// 同じ区切りの演出の状態を受け取る。
    /// </summary>
    /// <param name="context">演出全体が所有する接続先</param>
    internal OrcUppercutPromptStep(OrcPhaseBreakContext context) : base(context) {

    }
    /// <summary>
    /// この段階の時計を戻して、姿勢と表示を準備する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        OrcBossController owner = Owner;
        OrcPhaseBreakSettings settings = Settings;
        owner.Timeline.Stop();
        owner.Animator.Play(new AnimationPlayback() { Clip = owner.Profile.Model.BreakLoopClip, Restart = true,
            Loop = true, Speed = 1.0f });
        Context.Approach.Capture(owner, PhaseBreakPoints.Chin(owner, settings), settings.ApproachChinOffset);

    }
    /// <summary>
    /// 現在の段階を進め、次へ移れるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        ClashInput input = Owner.ClashInputReader.Read();
        Owner.ActionPrompt = Context.Prompt.Locate(Owner, input.Gamepad);
        return input.AttackPressed;

    }

}
