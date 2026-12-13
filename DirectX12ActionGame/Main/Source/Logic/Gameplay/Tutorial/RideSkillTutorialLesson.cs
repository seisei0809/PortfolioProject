namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 光の再使用待ち、自由移動、再入力での解除を実操作で案内する。
/// </summary>
internal sealed class RideSkillTutorialLesson : TutorialLesson {

    /// <summary>
    /// 説明、充填、発動、移動、解除の進行段階を保持する。
    /// </summary>
    private Phase phase;
    /// <summary>
    /// 自由移動や使用後の待ち時間を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 練習の名前を取得する。大きく出す名前はスキルの練習全体で共通にする。
    /// </summary>
    internal override string Title => "スキルを使ってみよう";
    /// <summary>
    /// 再使用待ちを見える状態から始める。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        ((RideSkill)session.Actor.CurrentSkill).SetCooldownProgress(0.7f);
        session.ExplainPaused("光は時間がたつと左上のスキルゲージがたまります", true);

    }
    /// <summary>
    /// 許可した段階だけスキルを受け付け、実際の解除まで確認する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        switch (phase) {

            case Phase.WaitReady:
                if (session.Actor.CurrentSkill.CanUse) {

                    phase = Phase.WaitStart;
                    session.FocusSkillGauge = false;
                    session.Prompt("ゲージがたまったら、スキルを使おう", "Skill");

                }
                break;
            case Phase.WaitStart:
                if (session.Actor.SkillActionActive) {

                    phase = Phase.PracticeMovement;
                    session.ExplainPaused("スキル中は空中を自由に移動できます");

                }
                break;
            case Phase.PracticeMovement:
                session.Allow("Move");
                session.Explain("方向入力で空中を移動してみよう");
                elapsed += session.DeltaSeconds;
                if (elapsed >= 3f) {

                    phase = Phase.WaitCancel;
                    session.Prompt("もう一度押すと解除します\nスタミナがなくなっても自動で解除されます", "Skill", "Move");

                }
                break;
            case Phase.WaitCancel:
                if (!session.Actor.SkillActionActive) {

                    session.HidePrompt();
                    elapsed = 0;
                    phase = Phase.AfterUse;

                }
                break;
            case Phase.AfterUse:
                elapsed += session.DeltaSeconds;
                Complete = elapsed >= 0.7f && session.Snapshot.Grounded;
                break;

        }

    }
    /// <summary>
    /// 説明と実操作を進める段階を表す。
    /// </summary>
    private enum Phase {

        WaitReady,
        WaitStart,
        PracticeMovement,
        WaitCancel,
        AfterUse

    }
}
