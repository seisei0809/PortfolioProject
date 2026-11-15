using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 落下死の瞬間にCameraの位置と画角を固定し、落ちていく対象だけを見続ける演出。
/// </summary>
internal sealed class FallDeathCamera : ICameraDirector {

    /// <summary>
    /// 固定したCameraの位置を保持する。
    /// </summary>
    private readonly Vector3 _position;
    /// <summary>
    /// 固定した縦画角（度）を保持する。
    /// </summary>
    private readonly float _fieldOfView;
    /// <summary>
    /// 見続ける対象を保持する。
    /// </summary>
    private readonly Character _target;

    /// <summary>
    /// 現在の表示から位置と画角を引き継いで固定する。
    /// </summary>
    /// <param name="current">死亡の瞬間に表示していた視点</param>
    /// <param name="target">落ちていく対象</param>
    internal FallDeathCamera(CameraView current, Character target) {

        _position = current.Position;
        _fieldOfView = current.FieldOfView;
        _target = target;

    }

    /// <summary>
    /// 位置と画角は動かさず、対象の狙い位置へ向ける。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    /// <returns>固定位置から対象を見る視点</returns>
    public CameraView Evaluate(float deltaSeconds) => new(_position, _target.AimPoint, _fieldOfView);

}
