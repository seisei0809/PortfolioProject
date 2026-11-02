using System.Numerics;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Cameraの視線ベクトルとYaw / Pitchを相互に変換する計算をまとめる。
/// </summary>
internal static class CameraAngles {

    /// <summary>
    /// 視線ベクトルからYawとPitchを求める。長さがほぼ0の時はどちらも0を返す。
    /// </summary>
    /// <param name = "direction">Cameraから見る先へ向かうWorld空間の視線ベクトル</param>
    /// <returns>Yaw、Pitch（degree）。Yawは World の Y 軸回り、Pitchは正で見下ろす</returns>
    internal static (float Yaw, float Pitch) LookAngles(Vector3 direction) {

        float length = direction.Length();
        if (length <= float.Epsilon) {

            return (0.0f, 0.0f);

        }

        float yaw = GameMath.YawDegreesOf(direction);
        float pitch = GameMath.RadiansToDegrees(MathF.Asin(Math.Clamp(-direction.Y / length, -1.0f, 1.0f)));
        return (yaw, pitch);

    }
    /// <summary>
    /// 指定した向きを、中心の向きから水平・垂直の半角以内へ寄せる。
    /// </summary>
    /// <param name = "yaw">寄せる前のYaw（degree）</param>
    /// <param name = "pitch">寄せる前のPitch（degree）</param>
    /// <param name = "centerYaw">画角の中心になるYaw（degree）</param>
    /// <param name = "centerPitch">画角の中心になるPitch（degree）</param>
    /// <param name = "halfHorizontal">水平方向に許す半角（degree）</param>
    /// <param name = "halfVertical">垂直方向に許す半角（degree）</param>
    /// <returns>中心から許容範囲へ寄せたYaw、Pitch（degree）</returns>
    internal static (float Yaw, float Pitch) ClampToward(float yaw, float pitch, float centerYaw, float centerPitch,
        float halfHorizontal, float halfVertical) {

        float clampedYaw = centerYaw + Math.Clamp(MathF.IEEERemainder(yaw - centerYaw, 360.0f), -halfHorizontal, halfHorizontal);
        float clampedPitch = centerPitch + Math.Clamp(pitch - centerPitch, -halfVertical, halfVertical);
        return (clampedYaw, clampedPitch);

    }

}
