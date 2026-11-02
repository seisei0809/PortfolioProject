using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 始点から終点へ直線で進み、途中で頂点の高さだけ持ち上がる跳躍の進行を担当する。
/// 着地の手前で叩きつけのTimelineを先行させる判定も持ち、ボスの登場・跳躍攻撃・飛ぶ斬撃で共通に使う。
/// </summary>
internal sealed class ParabolicHop {

    /// <summary>
    /// 地面を真下へ探す距離（m）。
    /// </summary>
    internal const float GroundProbeDistance = 200.0f;

    /// <summary>
    /// 跳び出した位置（足元）を保持する。
    /// </summary>
    private readonly Vector3 _from;
    /// <summary>
    /// 着地する位置（足元）を保持する。
    /// </summary>
    private readonly Vector3 _landing;
    /// <summary>
    /// 頂点の高さ（m）を保持する。
    /// </summary>
    private readonly float _apexHeight;
    /// <summary>
    /// 始点から着地までの秒数を保持する。
    /// </summary>
    private readonly float _flightSeconds;
    /// <summary>
    /// 頂点へ達する飛行時間の割合を保持する。0.5なら上昇と落下が同じ長さになる。
    /// </summary>
    private readonly float _apexProgress;
    /// <summary>
    /// 飛行を始めてからの経過秒数を保持する。着地後も超過した分を含む。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 先行するTimelineを始めたかを保持する。
    /// </summary>
    private bool _leadStarted;

    /// <summary>
    /// 跳び出した位置（足元）を取得する。
    /// </summary>
    internal Vector3 From => _from;
    /// <summary>
    /// 飛行を始めてからの経過秒数を取得する。
    /// </summary>
    internal float Elapsed => _elapsed;
    /// <summary>
    /// 飛行の進行率（0から1）を取得する。
    /// </summary>
    internal float Progress => Math.Clamp(_elapsed / _flightSeconds, 0.0f, 1.0f);
    /// <summary>
    /// 現在の進行率での足元の位置を取得する。
    /// </summary>
    internal Vector3 Foot {
        get {

            float k = Progress;
            Vector3 foot = Vector3.Lerp(_from, _landing, k);
            // 頂点の前後を別々の放物線でつなぎ、頂点の速度は両側とも0にする。
            float rise = Math.Clamp(k / _apexProgress, 0.0f, 1.0f);
            float fall = Math.Clamp((k - _apexProgress) / (1.0f - _apexProgress), 0.0f, 1.0f);
            foot.Y += _apexHeight * (k <= _apexProgress ? rise * (2.0f - rise) : 1.0f - fall * fall);
            return foot;

        }
    }
    /// <summary>
    /// 着地の位置に達したかを取得する。
    /// </summary>
    internal bool IsLanded => Progress >= 1.0f;
    /// <summary>
    /// 先行するTimelineを始めてからかを取得する。
    /// </summary>
    internal bool IsLeadStarted => _leadStarted;
    /// <summary>
    /// 跳躍の始点・終点・頂点の高さ・飛行時間を設定する。
    /// </summary>
    /// <param name="from">跳び出した位置（足元）</param>
    /// <param name="landing">着地する位置（足元）</param>
    /// <param name="apexHeight">頂点の高さ（m）</param>
    /// <param name="flightSeconds">始点から着地までの秒数</param>
    /// <param name="apexProgress">頂点へ達する時間の割合（0より大きく1未満）。既定は中央</param>
    internal ParabolicHop(Vector3 from, Vector3 landing, float apexHeight, float flightSeconds, float apexProgress = 0.5f) {

        _from = from;
        _landing = landing;
        _apexHeight = apexHeight;
        _flightSeconds = flightSeconds;
        if (!float.IsFinite(apexProgress) || apexProgress <= 0.0f || apexProgress >= 1.0f) {

            throw new ArgumentOutOfRangeException(nameof(apexProgress), "指定された値が許容範囲外です。");

        }
        _apexProgress = apexProgress;

    }
    /// <summary>
    /// 実時間の分だけ飛行を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void Advance(float deltaSeconds) => _elapsed += deltaSeconds;
    /// <summary>
    /// 着地の何秒前から先行Timelineを始めるかを判定する。始めるのは一度だけで、その瞬間にtrueを返す。
    /// </summary>
    /// <param name="leadSeconds">着地の何秒前に始めるか</param>
    /// <param name="overshoot">始めた瞬間に、先行Timelineへ進める超過秒数</param>
    /// <returns>このFrameで始めた場合はtrue</returns>
    internal bool TryBeginLead(float leadSeconds, out float overshoot) {

        // 着地の瞬間にTimeline内の衝撃の時刻が重なるよう、超過した分だけ先に進める。
        overshoot = _elapsed - (_flightSeconds - leadSeconds);
        if (_leadStarted || overshoot < 0.0f) {

            return false;

        }

        _leadStarted = true;
        return true;

    }

}
