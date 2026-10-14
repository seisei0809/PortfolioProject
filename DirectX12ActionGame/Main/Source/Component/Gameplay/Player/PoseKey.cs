using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1つのKeyframe。
/// </summary>
public sealed class PoseKey {

    /// <summary>
    /// Pose上の秒を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// Bone Local空間のEuler角（度、X / Y / Z）を取得または設定する。
    /// </summary>
    public float[] Rotation { get; set; } = [0.0f, 0.0f, 0.0f];

    /// <summary>
    /// Euler角をQuaternionへ変換する。Y・X・Zの順に回す。
    /// </summary>
    /// <returns>回転</returns>
    public Quaternion ToQuaternion() {

        const float DegreesToRadians = MathF.PI / 180.0f;
        return Quaternion.CreateFromYawPitchRoll(Rotation[1] * DegreesToRadians, Rotation[0] * DegreesToRadians, Rotation[2] * DegreesToRadians);

    }

}

