using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接点へ寄った構図。斧と妖精のぶつかりを大きく見せる。接点の近景は定点で保ち、振動だけを加える。
/// </summary>
internal sealed class ContactCloseClashShot : ClashShot {

    /// <summary>
    /// 回り込みの速さを、全体の設定の何倍にするか。近景は速く揺らさない。
    /// </summary>
    private const float OrbitSpeedScale = 1.5f;
    /// <summary>
    /// 回り込みの角度の振れ幅を、全体の設定の何倍にするか。近景は小さく揺らす。
    /// </summary>
    private const float OrbitAmplitudeScale = 0.5f;
    /// <summary>
    /// 注視点を接点から横へずらす距離（m）。
    /// </summary>
    private const float LookSide = 1.2f;
    /// <summary>
    /// 注視点を接点から下へずらす距離（m）。
    /// </summary>
    private const float LookDrop = 0.3f;

    /// <summary>
    /// 接点の近景を定点で保つかを取得する。
    /// </summary>
    internal override bool HoldView => true;
    /// <summary>
    /// 切替時の位相から、接点の近くを見る位置を返す。
    /// </summary>
    /// <param name="context">現在の位置関係</param>
    /// <param name="settings">この構図の距離・横ずれ・高さ</param>
    /// <param name="clash">せめぎあいのカメラ全体の設定</param>
    /// <returns>カメラの位置と注視点</returns>
    internal override (Vector3 Position, Vector3 Look) Compute(in ClashShotContext context, CameraShotPoint settings,
        OrcClashCameraSettings clash) {

        float angle = GameMath.DegreesToRadians(MathF.Sin(context.Time * clash.OrbitSpeed * OrbitSpeedScale) * clash.OrbitDegrees) * OrbitAmplitudeScale;
        Vector3 direction = context.Side * MathF.Cos(angle) + context.Axis * (MathF.Sin(angle) + settings.Side);
        Vector3 position = context.Contact + Vector3.Normalize(direction) * Math.Max(MinimumCameraDistance,
            settings.Distance) + Vector3.UnitY * settings.Height;
        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, context.Contact - position));
        return (position, context.Contact + right * LookSide - Vector3.UnitY * LookDrop);

    }

}
