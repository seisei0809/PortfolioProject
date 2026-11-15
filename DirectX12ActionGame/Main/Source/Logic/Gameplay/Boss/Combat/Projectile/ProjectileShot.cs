using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1発を撃ち出す時に、狙い方が使う値。
/// </summary>
/// <param name="Owner">撃つボス</param>
/// <param name="Value">飛び道具の設定</param>
/// <param name="Origin">撃ち出す位置</param>
/// <param name="Yaw">扇の中での角度（度）</param>
/// <param name="TargetVelocity">相手の平滑化した移動速度（m/秒）</param>
internal readonly record struct ProjectileShot(BossController Owner, ProjectileTimelineEvent Value, Vector3 Origin, float Yaw, Vector3 TargetVelocity) {

    /// <summary>
    /// 扇の角度だけ上向きの軸で回す回転を取得する。
    /// </summary>
    internal Quaternion Turn => Quaternion.CreateFromAxisAngle(Vector3.UnitY, GameMath.DegreesToRadians(-Yaw));

}
