using Seisei3DActionGame.Framework;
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
    /// 位置と向きを書き込むGameObjectを保持する。
    /// </summary>
    private readonly GameObject _gameObject;
    /// <summary>
    /// 画角を書き込む描画Cameraを保持する。
    /// </summary>
    private readonly Camera _camera;

    /// <summary>
    /// 書き込み先のGameObjectと描画Cameraを受け取って保持する。
    /// </summary>
    /// <param name = "gameObject">位置と向きを書き込むGameObject</param>
    /// <param name = "camera">画角を書き込む描画Camera</param>
    internal CameraPoseWriter(GameObject gameObject, Camera camera) {

        _gameObject = gameObject;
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

        float[] transformPosition = _gameObject.Transform.Position;
        transformPosition[0] = position.X;
        transformPosition[1] = position.Y;
        transformPosition[2] = position.Z;
        float[] rotation = _gameObject.Transform.Rotation;
        rotation[0] = pitch;
        rotation[1] = yaw;
        rotation[2] = 0.0f;
        _camera.FieldOfView = Math.Clamp(fieldOfView, MinFieldOfView, MaxFieldOfView);

    }

}
