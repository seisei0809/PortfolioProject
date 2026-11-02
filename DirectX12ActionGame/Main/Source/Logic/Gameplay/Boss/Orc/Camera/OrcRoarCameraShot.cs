using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの冒頭のカメラ。ボスだけを横から映し、咆哮とバリアを見せる間にPlayerを画面の外で接点へ配置できるようにする。
/// </summary>
internal sealed class OrcRoarCameraShot : ICameraDirector {

    /// <summary>
    /// カメラの設定を保持する。
    /// </summary>
    private readonly BossRoarCameraSettings _settings;
    /// <summary>
    /// ボスの顔のWorld位置を返す関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _bossHead;
    /// <summary>
    /// ボスからPlayerへ向かう水平な単位ベクトルを保持する。
    /// </summary>
    private readonly Vector3 _axis;
    /// <summary>
    /// 経過秒数を保持する。
    /// </summary>
    private float _time;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;

    /// <summary>
    /// ボスの顔を横から映すカメラを設定する。
    /// </summary>
    /// <param name="settings">カメラの設定</param>
    /// <param name="bossHead">ボスの顔のWorld位置を返す関数</param>
    /// <param name="axis">ボスからPlayerへ向かう水平な単位ベクトル</param>
    internal OrcRoarCameraShot(BossRoarCameraSettings settings, Func<Vector3> bossHead, Vector3 axis) {

        _settings = settings;
        _bossHead = bossHead;
        _axis = axis;

    }

    /// <summary>
    /// ボスの横から、顔の少し下を注視する視点を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Cameraの視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        _time += deltaSeconds;
        float k = Math.Clamp(_time / _settings.PushInSeconds, 0.0f, 1.0f);
        float eased = GameMath.SmoothStep(k);
        Vector3 head = _bossHead();
        Vector3 side = GameMath.LeftOf(_axis);
        Vector3 position = head + side * _settings.SideDistance + Vector3.UnitY * _settings.Height;
        Vector3 look = head - Vector3.UnitY * _settings.LookBelowHead;
        _shakeAmplitude = _settings.Shake;
        return BossCameraShake.Apply(new CameraView(position, look,
            _settings.StartFieldOfView + (_settings.EndFieldOfView - _settings.StartFieldOfView) * eased), _time,
            _settings.Shake, _settings.ShakeFrequency);

    }

}
