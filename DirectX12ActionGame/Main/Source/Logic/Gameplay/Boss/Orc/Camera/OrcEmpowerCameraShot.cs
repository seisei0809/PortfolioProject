using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 気の放出を合図に、顔の真正面から全身の構図へ引く共通の強化カメラ。
/// </summary>
internal sealed class OrcEmpowerCameraShot : ICameraDirector {

    /// <summary>
    /// 近景と遠景の構図を保持する。
    /// </summary>
    private readonly BossEmpowerCameraSettings _settings;
    /// <summary>
    /// 現在の顔の位置を得る関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _head;
    /// <summary>
    /// 現在の足元の位置を得る関数を保持する。
    /// </summary>
    private readonly Func<Vector3> _foot;
    /// <summary>
    /// ボスの正面の水平な単位ベクトルを保持する。
    /// </summary>
    private readonly Vector3 _axis;
    /// <summary>
    /// 放出の合図を受けたかを保持する。
    /// </summary>
    private bool _released;
    /// <summary>
    /// 引き始めてからの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;

    /// <summary>
    /// 正面の構図と、ボスの顔・足元への追従を設定する。
    /// </summary>
    /// <param name="settings">構図と引く時間</param>
    /// <param name="head">顔のWorld位置を返す関数</param>
    /// <param name="foot">足元のWorld位置を返す関数</param>
    /// <param name="axis">ボスの正面の水平な単位ベクトル</param>
    internal OrcEmpowerCameraShot(BossEmpowerCameraSettings settings, Func<Vector3> head, Func<Vector3> foot, Vector3 axis) {

        _settings = settings;
        _head = head;
        _foot = foot;
        _axis = axis;

    }

    /// <summary>
    /// 顔の正面を保ったまま、放出後だけ距離・高さ・画角を全身の構図へ移す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    /// <returns>現在のカメラの構図</returns>
    public CameraView Evaluate(float deltaSeconds) {

        if (_released) {

            _elapsed += deltaSeconds;

        }

        float progress = Math.Clamp(_elapsed / _settings.PullBackSeconds, 0.0f, 1.0f);
        float ease = 1.0f - MathF.Pow(1.0f - progress, 3.0f);
        Vector3 head = _head();
        Vector3 foot = _foot();
        // 近景・遠景を同じ正面軸に置き、気の放出後だけ急速に距離と画角を広げる。
        Vector3 close = head + _axis * _settings.CloseDistance + Vector3.UnitY * _settings.FaceHeightOffset;
        Vector3 wide = foot + _axis * _settings.WideDistance + Vector3.UnitY * _settings.WideHeight;
        Vector3 look = Vector3.Lerp(head, foot + Vector3.UnitY * _settings.WideLookHeight, ease);
        CameraView view = new(Vector3.Lerp(close, wide, ease), look,
            _settings.CloseFieldOfView + (_settings.WideFieldOfView - _settings.CloseFieldOfView) * ease);
        float impulse = _released ? (1 - progress) * (1 - progress) : 0;
        float amplitude = _settings.Shake * impulse;
        _shakeAmplitude = amplitude;
        return BossCameraShake.Apply(view, _elapsed, amplitude, _settings.ShakeFrequency);

    }

    /// <summary>
    /// 気と衝撃波の放出に合わせてカメラを引き始める。
    /// </summary>
    internal void Release() => _released = true;

}

