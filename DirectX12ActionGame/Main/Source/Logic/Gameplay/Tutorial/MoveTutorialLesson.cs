using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 目印まで移動してから元の位置へ戻る練習を担当する。
/// </summary>
internal sealed class MoveTutorialLesson : TutorialLesson {

    /// <summary>
    /// 復路を練習しているかを保持する。
    /// </summary>
    private bool returning;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "移動してみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "移動の操作は左の一覧で確認できます\n緑の目印まで移動してみよう";
    /// <summary>
    /// 移動だけを許可して前方へ目印を置く。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        session.Allow("Move");
        session.Explain("緑の目印まで移動しよう");
        session.Destination = new Vector3(0, 0, 18);
        session.Resume();

    }
    /// <summary>
    /// 到達後に目印を原点へ移し、帰ってきたら完了する。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        Vector3 delta = session.Actor.Position - session.Destination!.Value;
        if (new Vector2(delta.X, delta.Z).Length() > 0.8f) {

            return;

        }
        if (returning) {

            Complete = true;
            return;

        }
        returning = true;
        session.Destination = Vector3.Zero;
        session.Explain("元の目印まで戻ろう");

    }

}
