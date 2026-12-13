using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習相手へ実際にロックオンし、次のスキル練習へ対象を渡す。
/// </summary>
internal sealed class LockOnTutorialLesson : TutorialLesson {

    /// <summary>
    /// 練習相手の手前に立つ距離（m）を保持する。
    /// </summary>
    private const float StandDistance = 3.5f;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "ロックオンしてみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "ロックオンすると敵を狙い続けます\n白い目印が狙っている敵です";
    /// <summary>
    /// 相手の近くで対象選択を案内する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        session.SummonOpponent();
        // 次のスキルの練習まで同じ場所に立つので、どの属性の攻撃も届く近さへ置く。
        Vector3 place = session.Opponent.Position - Vector3.UnitZ * StandDistance;
        session.Actor.Motor.Teleport(new Vector3(place.X, session.Actor.FootOffset, place.Z));
        session.Actor.Motor.FaceImmediately(Vector3.UnitZ);
        session.ResetCamera();
        session.Prompt("敵をロックオンしよう", "LockOn");

    }
    /// <summary>
    /// 練習相手が実際に選択された時だけ完了する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) => Complete = session.Actor.LockOnTarget?.Character == session.Opponent;
}
