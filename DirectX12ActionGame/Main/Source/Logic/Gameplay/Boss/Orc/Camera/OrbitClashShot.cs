using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接点を横から捉え、ゆっくり回り込みながら両者の間を映す基準の構図。QTEの開始もこの動きから始める（2026-10-21、ユーザー決定）。
/// 距離・高さは全体の設定を使い、この構図だけの項目は持たない。
/// </summary>
internal sealed class OrbitClashShot : ClashShot {

    /// <summary>
    /// 注視点を接点から下へずらす距離（m）。
    /// </summary>
    private const float LookDrop = 0.5f;

    /// <summary>
    /// この構図の項目は持たないので、JSONのshotsに項目を要求しない。
    /// </summary>
    internal override bool NeedsSettings => false;
    /// <summary>
    /// 基準の縦画角は全体の設定を使う。
    /// </summary>
    /// <param name="clash">せめぎあいのカメラ全体の設定</param>
    /// <param name="shot">この構図の設定（使わない）</param>
    /// <returns>全体の縦画角（度）</returns>
    internal override float BaseFieldOfView(OrcClashCameraSettings clash, CameraShotPoint shot) => clash.FieldOfView;
    /// <summary>
    /// 切替時の位相から、接点を横から見る位置を返す。
    /// </summary>
    /// <param name="context">現在の位置関係</param>
    /// <param name="settings">この構図の設定（使わない）</param>
    /// <param name="clash">せめぎあいのカメラ全体の設定</param>
    /// <returns>カメラの位置と注視点</returns>
    internal override (Vector3 Position, Vector3 Look) Compute(in ClashShotContext context, CameraShotPoint settings,
        OrcClashCameraSettings clash) {

        float angle = GameMath.DegreesToRadians(MathF.Sin(context.Time * clash.OrbitSpeed) * clash.OrbitDegrees);
        Vector3 direction = context.Side * MathF.Cos(angle) + context.Axis * MathF.Sin(angle);
        Vector3 position = context.Contact + direction * Math.Max(MinimumCameraDistance, clash.Distance) + Vector3.UnitY * clash.Height;
        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, context.Contact - position));
        return (position, context.Contact + right - Vector3.UnitY * LookDrop);

    }

}
