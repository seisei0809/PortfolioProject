using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの構図1種類の基底。注視点とカメラの位置を、位置関係とJSONの距離・高さから決める。
/// 構図ごとの差は仮想メンバで表し、構図の名前による分岐を持たない。
/// </summary>
internal abstract class ClashShot {

    /// <summary>
    /// 距離の計算で、これより近くへ寄らない最小の距離（m）。
    /// </summary>
    protected const float MinimumCameraDistance = 1.0f;

    /// <summary>
    /// 切替時の視点、注視点、画角を保ち、接点の動きへ追従せず、振動を加える前の基準を保つかを取得する。
    /// </summary>
    internal virtual bool HoldView => false;
    /// <summary>
    /// JSONのshotsに、この構図の距離・横ずれ・高さの項目が必要かを取得する。
    /// </summary>
    internal virtual bool NeedsSettings => true;
    /// <summary>
    /// この構図の基準の縦画角（度）を返す。
    /// </summary>
    /// <param name="clash">せめぎあいのカメラ全体の設定</param>
    /// <param name="shot">この構図の設定</param>
    /// <returns>基準の縦画角（度）</returns>
    internal virtual float BaseFieldOfView(BossClashCameraSettings clash, BossClashShotSettings shot) => shot.FieldOfView;
    /// <summary>
    /// カメラの位置と注視点を決める。
    /// </summary>
    /// <param name="context">現在の位置関係</param>
    /// <param name="settings">この構図の距離・横ずれ・高さ</param>
    /// <param name="clash">せめぎあいのカメラ全体の設定</param>
    /// <returns>カメラの位置と注視点</returns>
    internal abstract (Vector3 Position, Vector3 Look) Compute(in ClashShotContext context, BossClashShotSettings settings, BossClashCameraSettings clash);

}
