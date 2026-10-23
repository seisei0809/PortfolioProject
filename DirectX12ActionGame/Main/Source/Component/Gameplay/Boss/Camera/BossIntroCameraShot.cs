using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出のカメラ。Player側から着地点を見上げ、ボスが着地して咆哮する間に上半身へ寄っていく。
/// </summary>
internal sealed class BossIntroCameraShot : ICameraDirector {

    /// <summary>
    /// カメラの設定を保持する。
    /// </summary>
    private readonly BossIntroCameraSettings _settings;
    /// <summary>
    /// 着地点の足元を保持する。
    /// </summary>
    private readonly Vector3 _landing;
    /// <summary>
    /// 着地点からPlayer側へ向かう水平な単位ベクトルを保持する。
    /// </summary>
    private readonly Vector3 _axis;
    /// <summary>
    /// ボスの現在の足元の位置を返す関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _bossPosition;
    /// <summary>
    /// 着地してから寄り始めた経過秒数を保持する。
    /// </summary>
    private float _pushElapsed;
    /// <summary>
    /// ボスが着地したかを保持する。
    /// </summary>
    private bool _landed;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;

    /// <summary>
    /// 着地点とPlayerの位置関係でカメラを設定する。
    /// </summary>
    /// <param name="settings">カメラの設定</param>
    /// <param name="landing">着地点の足元</param>
    /// <param name="player">Playerの足元</param>
    /// <param name="bossPosition">ボスの現在の足元の位置を返す関数</param>
    internal BossIntroCameraShot(BossIntroCameraSettings settings, Vector3 landing, Vector3 player, Func<Vector3> bossPosition) {

        _settings = settings;
        _landing = landing;
        _axis = GameMath.FlatDirection(player - landing, 1.0e-4f, -Vector3.UnitZ);
        _bossPosition = bossPosition;

    }

    /// <summary>
    /// 距離と高さを着地前後で補間し、ボスを注視する視点を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Cameraの視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        if (_landed) {

            _pushElapsed += deltaSeconds;

        }

        float k = Math.Clamp(_pushElapsed / _settings.PushInSeconds, 0.0f, 1.0f);
        float eased = GameMath.SmoothStep(k);
        float distance = _settings.StartDistance + (_settings.EndDistance - _settings.StartDistance) * eased;
        float height = _settings.StartHeight + (_settings.EndHeight - _settings.StartHeight) * eased;
        Vector3 right = GameMath.RightOf(_axis);
        Vector3 position = _landing + _axis * distance + right * _settings.SideOffset + Vector3.UnitY * height;
        Vector3 look = _bossPosition() + Vector3.UnitY * _settings.LookHeight;
        CameraView view = new(position, look, _settings.StartFieldOfView + (_settings.EndFieldOfView - _settings.StartFieldOfView) * eased);
        float impulse = _landed ? MathF.Pow(1 - Math.Clamp(_pushElapsed / _settings.LandingShakeSeconds, 0, 1), 2) : 0;
        float amplitude = _settings.LandingShake * impulse;
        _shakeAmplitude = amplitude;
        return BossCameraShake.Apply(view, _pushElapsed, amplitude, _settings.ShakeFrequency);

    }

    /// <summary>
    /// ボスが着地したことを知らせる。この瞬間から上半身へ寄り始める。
    /// </summary>
    internal void MarkLanded() => _landed = true;

}
