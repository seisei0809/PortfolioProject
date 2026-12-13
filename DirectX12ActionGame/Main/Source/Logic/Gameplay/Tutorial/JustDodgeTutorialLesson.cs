using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 円形予告を見てから命中直前に回避し、実際の属性特典を確認する。
/// </summary>
internal sealed class JustDodgeTutorialLesson : TutorialLesson {

    /// <summary>
    /// 回避の操作を案内済みかを保持する。
    /// </summary>
    private bool prompted;
    /// <summary>
    /// 成立後に特典を見せた秒数を保持する。
    /// </summary>
    private float bonusTime;
    /// <summary>
    /// 特典説明の確認へ進んだかを保持する。
    /// </summary>
    private bool explained;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "ジャスト回避を決めよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "敵の攻撃が当たる瞬間に回避すると\nジャスト回避になります";
    /// <summary>
    /// 相手を召喚し、円の内側にある緑の目印へ案内する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        session.SummonOpponent();
        session.Destination = new Vector3(0, 0, 12);
        session.Allow("Move");
        session.Explain("緑の目印へ移動して、敵の攻撃を回避します");

    }
    /// <summary>
    /// 実際の命中時刻とジャスト回避の成立を確認する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        if (explained) {

            session.Actor.ClearEncounterEffects();
            Complete = true;
            return;

        }
        if (session.Destination is { } point) {

            if (!session.Opponent.IsRuntimeReady || !session.Opponent.Motor.IsGrounded || Vector3.Distance(session.Actor.Position,
                point) > 0.8f) {

                return;

            }
            session.Destination = null;
            session.Actor.Motor.FaceImmediately(session.Opponent.Position - session.Actor.Position);
            session.AreaAttack.Enabled = true;
            session.AreaAttack.RestartCountdown(2);
            session.Allow();
            session.Explain("円が満ちる瞬間に回避すると、ジャスト回避になります");

        }
        if (session.Actor.JustDodgeActive || bonusTime > 0) {

            session.AreaAttack.Enabled = false;
            bonusTime += session.DeltaSeconds;
            if (bonusTime >= 0.6f) {

                explained = true;
                string bonus = session.Actor.CurrentSkill switch {

                    RideSkill => "光は妖精が自動で反撃します",
                    OrbSkill => "蒼はスキルゲージが増えます",
                    BurnSkill => "熱は移動・攻撃など全速度が上がります",
                    BlackHoleSkill => "茈は重力場で敵を拘束します",
                    _ => throw new InvalidOperationException("未登録のチュートリアル用スキルです。")

                };
                session.ExplainPaused("タイミングよく避けると時間が遅くなります\n" + bonus);

            }
            return;

        }
        if (!prompted && session.AreaAttack.SecondsUntilImpact <= 0.08f) {

            prompted = true;
            session.Prompt("今、回避して敵の攻撃を避けよう", "Dodge");

        }
        else if (prompted && session.Snapshot.Idle && session.AreaAttack.SecondsUntilImpact > 2) {

            prompted = false;
            session.ResetPlayer();
            session.Destination = new Vector3(0, 0, 2);
            session.Allow("Move");
            session.Explain("緑の目印へ戻って、タイミングを合わせてみよう");

        }

    }
}
