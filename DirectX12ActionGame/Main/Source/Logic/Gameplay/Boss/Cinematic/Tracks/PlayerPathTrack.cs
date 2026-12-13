using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーを台本の経路の位置と向きへ置き、最後の点へ置いたら位置の上書きをやめる。
/// </summary>
internal sealed class PlayerPathTrack : CinematicTrack {

    /// <summary>
    /// 指定時刻の状態を再現する対象であることを示す。
    /// </summary>
    internal override bool RestoresStateAtTime => true;

    /// <summary>
    /// 置くプレイヤーを保持する。
    /// </summary>
    private readonly PlayerController _player;
    /// <summary>
    /// World座標へ直した経路を保持する。
    /// </summary>
    private readonly CinematicPath _path;

    /// <summary>
    /// 最後の点へ置き終えたかを取得する。
    /// </summary>
    internal bool Ended { get; private set; }

    /// <summary>
    /// プレイヤーと、World座標へ直した経路を受け取る。
    /// </summary>
    /// <param name="player">置くプレイヤー</param>
    /// <param name="path">World座標の経路（足元の位置）</param>
    internal PlayerPathTrack(PlayerController player, CinematicPath path) {

        _player = player;
        _path = path;

    }
    /// <summary>
    /// 今の時刻の足元と向きへ置く。最後の点の後は呼出側が重力と接地を戻すので、置き続けない。
    /// 置き続けるとTeleportで毎Frame空中扱いになり、着地のClipの足元の補正が効かず床へ沈む。
    /// </summary>
    /// <param name="from">前の時刻</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        if (Ended) {

            return;

        }

        (Vector3 feet, Vector3 rotation) = _path.Evaluate(to);
        _player.Motor.Teleport(feet + Vector3.UnitY * _player.FootOffset);
        _player.Motor.FaceImmediately(GameMath.DirectionFromYaw(rotation.Y));
        _player.Motor.SnapFacing();
        _player.GameObject.Transform.Rotation[0] = rotation.X;
        _player.GameObject.Transform.Rotation[2] = rotation.Z;
        Ended = to >= _path.EndTime;

    }
    /// <summary>
    /// 台本の経路で付けた前後・左右の傾きを解除する。
    /// </summary>
    internal override void Stop() {

        _player.GameObject.Transform.Rotation[0] = 0.0f;
        _player.GameObject.Transform.Rotation[2] = 0.0f;

    }

}
