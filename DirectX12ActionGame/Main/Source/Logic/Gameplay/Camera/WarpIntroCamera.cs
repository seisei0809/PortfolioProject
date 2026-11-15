using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出のカメラ。魔法陣が開く間は引いて全体を見せ、体の描き出しでは足元の後ろからプレイヤーを中心に回り込みながら上がり、
/// 頭まで出る頃には真正面から撮る。
/// </summary>
internal sealed class WarpIntroCamera : ICameraDirector {

    /// <summary>
    /// 構図の設定を保持する。
    /// </summary>
    private readonly WarpIntroCameraSettings _settings;
    /// <summary>
    /// プレイヤーの足元を保持する。
    /// </summary>
    private readonly Vector3 _anchor;
    /// <summary>
    /// プレイヤーの正面の水平方向の角度（度）を保持する。
    /// </summary>
    private readonly float _facingDegrees;

    /// <summary>
    /// 魔法陣が開く間の進み（0から1）を取得または設定する。
    /// </summary>
    internal float CircleProgress { get; set; }
    /// <summary>
    /// 体を描き出す進み（0から1）を取得または設定する。0より大きくなると描き出しの構図へ切り替わる。
    /// </summary>
    internal float FormProgress { get; set; }

    /// <summary>
    /// 足元と向きを固定して、登場のカメラを作る。
    /// </summary>
    /// <param name="settings">構図の設定</param>
    /// <param name="anchor">プレイヤーの足元</param>
    /// <param name="forward">プレイヤーの正面</param>
    internal WarpIntroCamera(WarpIntroCameraSettings settings, Vector3 anchor, Vector3 forward) {

        _settings = settings;
        _anchor = anchor;
        _facingDegrees = MathF.Atan2(forward.X, forward.Z) * 180.0f / MathF.PI;

    }

    /// <summary>
    /// 現在の段階の2つの構図の間を補間して、視点を求める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    /// <returns>登場演出の視点</returns>
    public CameraView Evaluate(float deltaSeconds) {

        bool forming = FormProgress > 0.0f;
        WarpIntroCameraPoint from = forming ? _settings.FormStart : _settings.CircleStart;
        WarpIntroCameraPoint to = forming ? _settings.FormEnd : _settings.CircleEnd;
        float t = GameMath.SmoothStep(Math.Clamp(forming ? FormProgress : CircleProgress, 0.0f, 1.0f));
        float yaw = GameMath.DegreesToRadians(_facingDegrees + float.Lerp(from.YawDegrees, to.YawDegrees, t));
        Vector3 direction = new(MathF.Sin(yaw), 0.0f, MathF.Cos(yaw));
        Vector3 position = _anchor + direction * float.Lerp(from.Distance, to.Distance, t) + Vector3.UnitY * float.Lerp(from.Height, to.Height, t);
        Vector3 lookAt = _anchor + Vector3.UnitY * float.Lerp(from.LookHeight, to.LookHeight, t);
        return new CameraView(position, lookAt, _settings.FieldOfView);

    }

}
