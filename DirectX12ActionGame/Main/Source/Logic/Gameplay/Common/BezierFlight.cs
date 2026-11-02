using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 曲線の評価と到着通知を共有し、通知を1回だけ実行する飛行部品。
/// </summary>
internal sealed class BezierFlight {

    /// <summary>
    /// 現在の曲線を評価する機能を保持する。
    /// </summary>
    private Func<float, Vector3>? _curve;
    /// <summary>
    /// 到着した時に1回だけ実行する通知を保持する。
    /// </summary>
    private Action<Vector3>? _arrival;
    /// <summary>
    /// 始点から終点までの秒数を保持する。
    /// </summary>
    private float _seconds;
    /// <summary>
    /// 最後に評価した位置を保持する。
    /// </summary>
    private Vector3 _position;

    /// <summary>
    /// 新しい曲線と到着通知を設定する。
    /// </summary>
    /// <param name = "seconds">飛行する秒数</param>
    /// <param name = "curve">進行率から位置を求める機能</param>
    /// <param name = "arrival">到着時の通知</param>
    internal void Begin(float seconds, Func<float, Vector3> curve, Action<Vector3> arrival) {

        if (!float.IsFinite(seconds) || seconds <= 0) {

            throw new ArgumentOutOfRangeException(nameof(seconds), "指定された値が許容範囲外です。");

        }

        _seconds = seconds;
        _curve = curve ?? throw new ArgumentNullException(nameof(curve), "参照にはnullを指定できません。");
        _arrival = arrival ?? throw new ArgumentNullException(nameof(arrival), "参照にはnullを指定できません。");
        _position = curve(0);

    }
    /// <summary>
    /// 所有者の経過時間から曲線を評価し、終点で到着を通知する。
    /// </summary>
    /// <param name = "elapsed">所有者が進めた飛行の経過秒数</param>
    /// <returns>表示位置</returns>
    internal Vector3 Sample(float elapsed) {

        if (_curve is null) {

            return _position;

        }

        float progress = Math.Clamp(elapsed / _seconds, 0, 1);
        _position = _curve(progress);
        if (progress >= 1) {

            Action<Vector3>? arrived = _arrival;
            _arrival = null;
            _curve = null;
            arrived?.Invoke(_position);

        }

        return _position;

    }
    /// <summary>
    /// 到着通知を取り消し、飛行を終了する。
    /// </summary>
    internal void Cancel() {

        _curve = null;
        _arrival = null;

    }

}
