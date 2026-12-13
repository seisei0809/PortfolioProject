namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 蒼の攻撃による充填と、長押し・解放・着弾を案内する。
/// </summary>
internal sealed class OrbSkillTutorialLesson : TutorialLesson {

    /// <summary>
    /// 充填、説明、発射、着弾後の進行段階を保持する。
    /// </summary>
    private Phase phase;
    /// <summary>
    /// 開始時の命中番号を保持する。
    /// </summary>
    private int impact;
    /// <summary>
    /// 着弾を見せる時間を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// チャージまたは発射を実際に開始したかを保持する。
    /// </summary>
    private bool launched;

    /// <summary>
    /// 練習の名前を取得する。大きく出す名前はスキルの練習全体で共通にする。
    /// </summary>
    internal override string Title => "スキルを使ってみよう";
    /// <summary>
    /// あと一撃で充填される状態にして、実際の攻撃を促す。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        OrbSkill skill = (OrbSkill)session.Actor.CurrentSkill;
        skill.SetGaugeRatio(0.95f);
        impact = skill.Projectile.HitSerial;
        session.Prompt("蒼は攻撃を当てるとゲージがたまります\n敵を一度攻撃してみよう", "Attack", "Move");

    }
    /// <summary>
    /// ゲージが満ちてから説明し、実際の着弾まで待つ。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        OrbSkill skill = (OrbSkill)session.Actor.CurrentSkill;
        switch (phase) {

            case Phase.WaitHit:
                if (skill.CanUse && session.Snapshot.Idle) {

                    phase = Phase.ExplainCharge;
                    session.ExplainPaused("攻撃が当たってゲージが満ちました\n満タンになるとスキルを使えます", true);

                }
                break;
            case Phase.ExplainCharge:
                phase = Phase.WaitImpact;
                session.FocusSkillGauge = false;
                session.Prompt("長押しでチャージ、離すと発射します\n最大で合図が鳴り、途中でも発射できます", "Skill");
                break;
            case Phase.WaitImpact:
                launched |= session.Actor.SkillActionActive || skill.Projectile.IsFlying;
                if (skill.Projectile.HitSerial > impact) {

                    phase = Phase.AfterImpact;
                    session.HidePrompt();
                    session.Allow();
                    session.Explain("チャージするほど大きな範囲を攻撃できます");

                }
                else if (launched && !session.Actor.SkillActionActive && !skill.Projectile.IsFlying) {

                    // 外れた場合も、再充填を強要せず同じ発射練習を続けられるようにする。
                    launched = false;
                    skill.SetGaugeRatio(1);
                    session.Prompt("敵を狙って、もう一度チャージして離そう", "Skill");

                }
                break;
            case Phase.AfterImpact:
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
        ExplainCharge,
        WaitImpact,
        AfterImpact

    }
}
