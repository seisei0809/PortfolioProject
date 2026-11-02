using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 決めたCameraの位置・向き・画角を、GameObjectのTransformとCameraへ書き込む。
/// </summary>
internal sealed class CameraPoseWriter {

    /// <summary>
    /// 縦画角の下限（度）を保持する。
    /// </summary>
    private const float MinFieldOfView = 20.0f;
    /// <summary>
    /// 縦画角の上限（度）を保持する。
    /// </summary>
    private const float MaxFieldOfView = 100.0f;
    /// <summary>
    /// 画角を書き込む描画Cameraを保持する。
    /// </summary>
    private readonly Camera _camera;

    /// <summary>
    /// 戦闘中の画角の範囲を適用する描画カメラを受け取る。
    /// </summary>
    /// <param name = "camera">画角を書き込む描画Camera</param>
    internal CameraPoseWriter(Camera camera) {

        _camera = camera;

    }
    /// <summary>
    /// 位置と向きをTransformへ、画角を範囲内へ丸めてCameraへ書き込む。
    /// </summary>
    /// <param name = "position">書き込むCameraのWorld座標</param>
    /// <param name = "pitch">書き込むPitch（degree）</param>
    /// <param name = "yaw">書き込むYaw（degree）</param>
    /// <param name = "fieldOfView">書き込む縦画角（度）。範囲外は丸める</param>
    internal void Write(Vector3 position, float pitch, float yaw, float fieldOfView) {

        _camera.SetPose(position, pitch, yaw, Math.Clamp(fieldOfView, MinFieldOfView, MaxFieldOfView));

    }

}
