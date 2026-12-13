namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 選択中のスキルに対応する練習へ接続し、直前の対象と位置を保つ。
/// </summary>
internal sealed class SkillTutorialLesson : TutorialLesson {

    /// <summary>
    /// 実際のスキルに合わせた練習を保持する。
    /// </summary>
    private TutorialLesson? practice;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "スキルを使ってみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "スキルは属性ごとに使い方が違います\n選んだ属性のスキルを練習します";
    /// <summary>
    /// ロックオン練習の位置と対象を引き継ぐ。
    /// </summary>
    internal override bool PreservePlayerOnEntry => true;
    /// <summary>
    /// 選択中のスキルから案内を決める。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        practice = session.Actor.CurrentSkill switch {

            RideSkill => new RideSkillTutorialLesson(),
            OrbSkill => new OrbSkillTutorialLesson(),
            BurnSkill => new BurnSkillTutorialLesson(),
            BlackHoleSkill => new BlackHoleSkillTutorialLesson(),
            _ => throw new InvalidOperationException("未登録のチュートリアル用スキルです。")

        };
        practice.Begin(session);

    }
    /// <summary>
    /// 実際の使用結果を確認した練習の成否を反映する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        practice!.Tick(session);
        Complete = practice.Complete;

    }
}
