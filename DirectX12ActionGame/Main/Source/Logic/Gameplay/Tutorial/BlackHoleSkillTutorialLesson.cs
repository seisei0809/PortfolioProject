namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 茈の時間による準備と、引き寄せて拘束するスキルを案内する。
/// </summary>
internal sealed class BlackHoleSkillTutorialLesson : TutorialLesson {

    /// <summary>
    /// 再使用待ち、発動、説明、使用後の進行段階を保持する。
    /// </summary>
    private Phase phase;
    /// <summary>
    /// 領域を見せる時間を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 練習の名前を取得する。大きく出す名前はスキルの練習全体で共通にする。
    /// </summary>
    internal override string Title => "スキルを使ってみよう";
    /// <summary>
    /// 時間でゲージが満ちる過程を見せる。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        ((BlackHoleSkill)session.Actor.CurrentSkill).Field.SetCooldownProgress(0.7f);
        session.ExplainPaused("茈は時間がたつと左上のスキルゲージがたまります", true);

    }
    /// <summary>
    /// 実際に領域が展開してから拘束の効果を説明する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        BlackHoleSkill skill = (BlackHoleSkill)session.Actor.CurrentSkill;
        switch (phase) {

            case Phase.WaitReady:
                if (skill.CanUse) {

                    phase = Phase.WaitField;
                    session.FocusSkillGauge = false;
                    session.Prompt("ゲージがたまったら、スキルを使おう", "Skill");

                }
                break;
            case Phase.WaitField:
                if (skill.Field.BlackHoleActive) {

                    phase = Phase.AfterUse;
                    session.ExplainPaused("茈は敵を引き寄せて拘束します\n領域の中の敵を攻撃しやすくなります");

                }
                break;
            case Phase.AfterUse:
                session.Allow("Move", "Attack");
                elapsed += session.DeltaSeconds;
                Complete = elapsed >= 1.5f;
                break;

        }

    }
    /// <summary>
    /// 説明と実操作を進める段階を表す。
    /// </summary>
    private enum Phase {

        WaitReady,
        WaitField,
        AfterUse

    }
}
