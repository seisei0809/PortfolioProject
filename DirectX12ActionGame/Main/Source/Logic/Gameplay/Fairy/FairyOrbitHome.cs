using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの足元から見た位置の周りを、水平の円に上下の揺れを重ねて回る周回。状態を持たないため共有Instanceを使う。
/// </summary>
internal sealed class FairyOrbitHome : IFairyHome {

    /// <summary>
    /// 追従の位置を経路へ移す必要はないため、常にfalseを返す。
    /// </summary>
    public bool BlendsIntoPath => false;

    /// <summary>
    /// 状態を持たない共有Instanceを取得する。
    /// </summary>
    internal static FairyOrbitHome Instance { get; } = new();

    /// <summary>
    /// 上下の揺れの角度の倍率を保持する。水平の円より速く揺らして同じ高さを回り続けないようにする。
    /// </summary>
    private const float OrbitVerticalFrequency = 2.0f; // 上下の揺れの角度の倍率
    /// <summary>
    /// 上下の揺れの振幅（半径に掛ける倍率）を保持する。
    /// </summary>
    private const float OrbitVerticalAmplitude = 0.5f; // 上下の揺れの振幅（半径に掛ける倍率）

    /// <summary>
    /// Playerの周りの周回位置を求める。
    /// </summary>
    /// <param name = "input">時刻・所有者の位置と向き・周回の調整値</param>
    /// <returns>周回位置</returns>
    public Vector3 Evaluate(FairyHomeInput input) {

        float angle = FairyFlightMath.OrbitAngle(input);
        Vector3 center = input.OwnerPosition + FairyFlightMath.LocalToWorld(input.OwnerForward, input.Orbit.Offset);
        // 水平の円に上下の揺れを重ね、同じ高さを回り続けないようにする。
        return center + new Vector3(MathF.Cos(angle) * input.Orbit.Radius,
            MathF.Sin(angle * OrbitVerticalFrequency) * input.Orbit.Radius * OrbitVerticalAmplitude, MathF.Sin(angle) * input.Orbit.Radius);

    }

}
