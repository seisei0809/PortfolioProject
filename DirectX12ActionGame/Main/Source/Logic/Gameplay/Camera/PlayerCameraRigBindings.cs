using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決した追従対象・Camera・部品をまとめる。
/// </summary>
internal sealed class PlayerCameraRigBindings {

    /// <summary>
    /// 追従するPlayerを取得または設定する。
    /// </summary>
    internal required PlayerController Player { get; init; }
    /// <summary>
    /// 描画Cameraを取得または設定する。
    /// </summary>
    internal required Camera ViewCamera { get; init; }
    /// <summary>
    /// 通常時のYaw・Pitch・距離の目標値と、Zoom・回転の入力を担当する部品を取得または設定する。
    /// </summary>
    internal required CameraOrbitInput Orbit { get; init; }
    /// <summary>
    /// Lock-on構図を決める部品を取得または設定する。
    /// </summary>
    internal required LockOnFramer LockOn { get; init; }
    /// <summary>
    /// 位置・向き・画角をTransformとCameraへ書き込む部品を取得または設定する。
    /// </summary>
    internal required CameraPoseWriter PoseWriter { get; init; }
    /// <summary>
    /// カメラの揺れを振動へ変えて送る部品を保持する。
    /// </summary>
    internal required CameraRumble Rumble { get; init; }

}
