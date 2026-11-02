using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの顔を、ボス側から見る構図。表情の変化が見える。
/// </summary>
internal sealed class PlayerFaceClashShot : ClashShot {

    /// <summary>
    /// Playerの顔の斜め前（ボスの側）から見る位置を返す。
    /// </summary>
    /// <param name="context">現在の位置関係</param>
    /// <param name="settings">この構図の距離・横ずれ・高さ</param>
    /// <param name="clash">せめぎあいのカメラ全体の設定（使わない）</param>
    /// <returns>カメラの位置と注視点</returns>
    internal override (Vector3 Position, Vector3 Look) Compute(in ClashShotContext context, CameraShotPoint settings,
        OrcClashCameraSettings clash) => (context.PlayerHead - context.Axis * settings.Distance + context.Side * settings.Side + Vector3.UnitY * settings.Height, context.PlayerHead);

}
