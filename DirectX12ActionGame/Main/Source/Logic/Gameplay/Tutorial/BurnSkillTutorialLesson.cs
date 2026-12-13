namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 熱の命中蓄積を共通デバフHUDで見せ、任意の個数での発動を案内する。
/// </summary>
internal sealed class BurnSkillTutorialLesson : TutorialLesson {

    /// <summary>
    /// 蓄積、説明、発動、使用後の進行段階を保持する。
    /// </summary>
    private Phase phase;
    /// <summary>
    /// 爆発を見せる時間を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 練習の名前を取得する。大きく出す名前はスキルの練習全体で共通にする。
    /// </summary>
    internal override string Title => "スキルを使ってみよう";
    /// <summary>
    /// 実際の攻撃で最初の蓄積を付ける。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) => session.Prompt("熱は攻撃を当てると敵に炎がたまります\n敵を一度攻撃してみよう", "Attack", "Move");
    /// <summary>
    /// 蓄積後も攻撃を許可し、スキルを使うまで案内を残す。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        BurnSkill skill = (BurnSkill)session.Actor.CurrentSkill;
        int stacks = skill.Stacks.BurnStacks(session.Opponent);
        switch (phase) {

            case Phase.WaitHit:
                if (stacks > 0 && session.Snapshot.Idle) {

                    phase = Phase.ExplainUse;
                    session.ExplainPaused("炎が1個以上あればスキルを使えます\n最大10個なので、適度に使いましょう", true);

                }
                break;
            case Phase.ExplainUse:
                phase = Phase.WaitUse;
                session.FocusSkillGauge = false;
                session.Guide("追加で攻撃しても、そのままスキルを使ってもOK", "Skill", "Attack", "Skill", "Move");
                break;
            case Phase.WaitUse:
                if (stacks == 0) {

                    phase = Phase.AfterUse;
                    session.HidePrompt();
                    session.Allow();

                }
                break;
            case Phase.AfterUse:
                elapsed += session.DeltaSeconds;
                Complete = elapsed >= 1;
                break;

        }

    }
    /// <summary>
    /// 説明と実操作を進める段階を表す。
    /// </summary>
    private enum Phase {

        WaitHit,
        ExplainUse,
        WaitUse,
        AfterUse

    }
}
