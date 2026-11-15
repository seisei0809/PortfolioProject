using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地点を足場の座標で保持し、足場が回った後のWorld位置を返す。
/// </summary>
internal sealed class DragonFloorPoint {

    /// <summary>
    /// 足場の中心を基準にした着地点を保持する。
    /// </summary>
    private readonly Vector3 _offset;
    /// <summary>
    /// 着地点を決めた時の足場の角度を保持する。
    /// </summary>
    private readonly float _yaw;

    /// <summary>
    /// 床の番号を取得する。中央は-1。
    /// </summary>
    internal int Lane { get; }
    /// <summary>
    /// 床の上面の高さを取得する。
    /// </summary>
    internal float Height { get; }
    /// <summary>
    /// 着地点を運ぶ足場を取得する。中央の床はnull。
    /// </summary>
    internal RotatingPlatform? Platform { get; }
    /// <summary>
    /// 現在の足場に合わせた着地点を取得する。
    /// </summary>
    internal Vector3 Position {
        get {

            if (Platform is null) {

                return _offset;

            }

            float delta = GameMath.DegreesToRadians(Platform.GameObject.Transform.Rotation[1] - _yaw);
            return Platform.GameObject.Transform.GetPosition() + Vector3.Transform(_offset, Quaternion.CreateFromAxisAngle(Vector3.UnitY, delta));

        }
    }

    /// <summary>
    /// 決めた着地点と、その床を受け取る。
    /// </summary>
    /// <param name="position">Worldの着地点</param>
    /// <param name="lane">床の番号</param>
    /// <param name="height">床の上面の高さ</param>
    /// <param name="platform">回転する足場。中央ならnull</param>
    internal DragonFloorPoint(Vector3 position, int lane, float height, RotatingPlatform? platform) {

        Lane = lane;
        Height = height;
        Platform = platform;
        _offset = position - (platform?.GameObject.Transform.GetPosition() ?? Vector3.Zero);
        _yaw = platform?.GameObject.Transform.Rotation[1] ?? 0.0f;

    }

}
