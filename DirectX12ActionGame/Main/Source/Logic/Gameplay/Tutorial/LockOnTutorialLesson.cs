using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習相手へ実際にロックオンし、次のスキル練習へ対象を渡す。
/// </summary>
internal sealed class LockOnTutorialLesson : TutorialLesson {

    /// <summary>
    /// 相手の近くで対象選択を案内する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        session.SummonOpponent();
        session.Actor.Motor.Teleport(new Vector3(0, session.Actor.FootOffset, 2));
        session.Actor.Motor.FaceImmediately(Vector3.UnitZ);
        session.ResetCamera();
        session.Prompt("ロックオンすると敵を狙い続けます\n白い目印を確認しよう", "LockOn");

    }
    /// <summary>
    /// 練習相手が実際に選択された時だけ完了する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) => Complete = session.Actor.LockOnTarget?.Character == session.Opponent;
}
