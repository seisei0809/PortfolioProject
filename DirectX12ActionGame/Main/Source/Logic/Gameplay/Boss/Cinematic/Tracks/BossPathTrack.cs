using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスを台本の経路の位置と向き（傾きを含む）へ毎Frame置き、終了時に傾きを戻す。
/// </summary>
internal sealed class BossPathTrack : CinematicTrack {

    /// <summary>
    /// 指定時刻の状態を再現する対象であることを示す。
    /// </summary>
    internal override bool RestoresStateAtTime => true;

    /// <summary>
    /// 置くボスを保持する。
    /// </summary>
    private readonly BossController _boss;
    /// <summary>
    /// World座標へ直した経路を保持する。
    /// </summary>
    private readonly CinematicPath _path;

    /// <summary>
    /// ボスと、World座標へ直した経路を受け取る。
    /// </summary>
    /// <param name="boss">置くボス</param>
    /// <param name="path">World座標の経路</param>
    internal BossPathTrack(BossController boss, CinematicPath path) {

        _boss = boss;
        _path = path;

    }
    /// <summary>
    /// 今の時刻の位置と向きへ置く。
    /// </summary>
    /// <param name="from">前の時刻</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        (Vector3 position, Vector3 rotation) = _path.Evaluate(to);
        _boss.Motor.Teleport(position);
        _boss.Motor.FaceImmediately(GameMath.DirectionFromYaw(rotation.Y));
        // 経路の補間で確定した向きは、停止中も同じ姿勢で表示する。
        _boss.Motor.SnapFacing();
        float[] transform = _boss.GameObject.Transform.Rotation;
        transform[0] = rotation.X;
        transform[2] = rotation.Z;

    }
    /// <summary>
    /// 経路で付けた前後・左右の傾きを0へ戻す。
    /// </summary>
    internal override void Stop() {

        float[] rotation = _boss.GameObject.Transform.Rotation;
        rotation[0] = 0.0f;
        rotation[2] = 0.0f;

    }

}
