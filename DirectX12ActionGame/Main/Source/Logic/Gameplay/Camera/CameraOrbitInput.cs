using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常時のCameraの回転とZoomの入力を読み、Yaw・Pitch・距離の目標値を保持する。
/// </summary>
internal sealed class CameraOrbitInput {

    /// <summary>
    /// Orbitの感度や範囲などの調整値を保持する。
    /// </summary>
    private readonly CameraOrbitSettings _settings;
    /// <summary>
    /// 解決済みLook Actionを保持する。Right Stickの回転に使う。
    /// </summary>
    private readonly InputAction _look;
    /// <summary>
    /// 解決済みZoom Actionを保持する。距離の増減に使う。
    /// </summary>
    private readonly InputAction _zoom;
    /// <summary>
    /// このFrameのMouse移動量を返す処理を保持する。Cursor解放中は0を返す。
    /// </summary>
    private readonly Func<Vector2> _readMouse;

    /// <summary>
    /// 通常時のYaw（degree）を取得または設定する。
    /// </summary>
    internal float Yaw { get; set; }
    /// <summary>
    /// 通常時のPitch（degree）を取得または設定する。正の値で見下ろす。
    /// </summary>
    internal float Pitch { get; set; }
    /// <summary>
    /// Playerから通常時のCameraまでの距離を取得または設定する。
    /// </summary>
    internal float Distance { get; set; }
    /// <summary>
    /// 調整値と入力Actionを受け取り、初期距離を範囲内へ丸めて保持する。
    /// </summary>
    /// <param name = "settings">Orbit・Zoomの調整値</param>
    /// <param name = "look">Right StickのLook Action</param>
    /// <param name = "zoom">ZoomのAction</param>
    /// <param name = "readMouse">このFrameのMouse移動量を返す処理。Cursor解放中は0を返す</param>
    /// <param name = "initialDistance">通常時の初期距離</param>
    internal CameraOrbitInput(CameraOrbitSettings settings, InputAction look, InputAction zoom, Func<Vector2> readMouse,
        float initialDistance) {

        _settings = settings;
        _look = look;
        _zoom = zoom;
        _readMouse = readMouse;
        Distance = Math.Clamp(initialDistance, settings.MinDistance, settings.MaxDistance);

    }
    /// <summary>
    /// Pitchを通常時の上下限へ丸める。
    /// </summary>
    /// <param name = "pitch">丸める前のPitch（degree）</param>
    /// <returns>上下限の範囲内のPitch（degree）</returns>
    internal float ClampPitch(float pitch) => Math.Clamp(pitch, _settings.MinPitch, _settings.MaxPitch);
    /// <summary>
    /// ZoomとMouse / Right Stickの回転を1Frame分読む。Lock-on中は距離だけ変え、向きは読まない。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <param name = "lockedOn">Lock-on中ならtrue</param>
    internal void Read(float deltaSeconds, bool lockedOn) {

        Distance = Math.Clamp(Distance + _zoom.ReadValue<float>() * _settings.ZoomSpeed * deltaSeconds,
            _settings.MinDistance, _settings.MaxDistance);
        if (lockedOn) {

            return;

        }

        // MouseはFrameごとの移動量、Right Stickは秒あたりの回転速度として扱う。Cursor解放中はMouseで回さない。
        Vector2 mouse = _readMouse();
        Vector2 stick = _look.ReadVector2(InputDevice.Gamepad);
        Yaw += mouse.X * _settings.MouseSensitivity + stick.X * _settings.GamepadLookSpeed * deltaSeconds;
        Pitch = Math.Clamp(Pitch + mouse.Y * _settings.MouseSensitivity - stick.Y * _settings.GamepadLookSpeed * deltaSeconds,
            _settings.MinPitch, _settings.MaxPitch);

    }

}

/// <summary>
/// Orbit・Zoomの調整値。PlayerCameraRigのSerialize項目から作る。
/// </summary>
internal sealed record CameraOrbitSettings {

    /// <summary>
    /// 1秒あたりのZoom量を取得する。
    /// </summary>
    internal required float ZoomSpeed { get; init; }
    /// <summary>
    /// Zoomの最小距離を取得する。
    /// </summary>
    internal required float MinDistance { get; init; }
    /// <summary>
    /// Zoomの最大距離を取得する。
    /// </summary>
    internal required float MaxDistance { get; init; }
    /// <summary>
    /// Mouse移動量1あたりの回転角度を取得する。
    /// </summary>
    internal required float MouseSensitivity { get; init; }
    /// <summary>
    /// Right Stickを倒し切った時の1秒あたりの回転角度を取得する。
    /// </summary>
    internal required float GamepadLookSpeed { get; init; }
    /// <summary>
    /// Pitchの下限を取得する。
    /// </summary>
    internal required float MinPitch { get; init; }
    /// <summary>
    /// Pitchの上限を取得する。
    /// </summary>
    internal required float MaxPitch { get; init; }

}
