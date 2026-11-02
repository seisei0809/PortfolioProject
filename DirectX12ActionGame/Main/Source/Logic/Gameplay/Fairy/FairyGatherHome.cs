using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一点（接点）の周りを速めに回る周回。集めた妖精同士が重なりすぎないように、角度と半径を広げる。
/// </summary>
internal sealed class FairyGatherHome : IFairyHome {

    /// <summary>
    /// 周回の中心の一点を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 周回半径の倍率を保持する。
    /// </summary>
    private float _radiusScale = 1.0f;

    /// <summary>
    /// 追従の位置を経路へ移す必要はないため、常にfalseを返す。
    /// </summary>
    public bool BlendsIntoPath => false;

    /// <summary>
    /// 集合中の周回の角速度の倍率を保持する。通常の周回より速く回す。
    /// </summary>
    private const float GatherSpeedScale = 2.5f; // 集合中の周回の角速度の倍率
    /// <summary>
    /// 上下の揺れの角速度の倍率を保持する。
    /// </summary>
    private const float GatherVerticalSpeed = 1.5f; // 上下の揺れの角速度の倍率
    /// <summary>
    /// 上下の揺れの振幅（半径に掛ける倍率）を保持する。
    /// </summary>
    private const float GatherVerticalAmplitude = 0.6f; // 上下の揺れの振幅（半径に掛ける倍率）

    /// <summary>
    /// 中心の周りの周回位置を求める。
    /// </summary>
    /// <param name = "input">時刻・所有者の位置と向き・周回の調整値</param>
    /// <returns>周回位置</returns>
    public Vector3 Evaluate(FairyHomeInput input) {

        float gatherAngle = FairyFlightMath.OrbitAngle(input) * GatherSpeedScale;
        float radius = input.Orbit.Radius * _radiusScale;
        return _center + new Vector3(MathF.Cos(gatherAngle) * radius,
            MathF.Sin(gatherAngle * GatherVerticalSpeed) * radius * GatherVerticalAmplitude, MathF.Sin(gatherAngle) * radius);

    }

    /// <summary>
    /// 中心と半径の倍率を設定する。
    /// </summary>
    /// <param name = "center">周回の中心のWorld位置</param>
    /// <param name = "radiusScale">周回半径の倍率</param>
    internal void Set(Vector3 center, float radiusScale) {

        _center = center;
        _radiusScale = radiusScale;

    }

}
