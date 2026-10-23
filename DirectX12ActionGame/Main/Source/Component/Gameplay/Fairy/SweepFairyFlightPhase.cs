using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 横薙ぎの区間。手元から弧の始点へ集まり、弧を描いて払い、終わると帰還へ移る。
/// </summary>
internal sealed class SweepFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// 弧と判定を持つ横薙ぎの軌跡を保持する。
    /// </summary>
    private readonly SweepFairyFlight _flight;
    /// <summary>
    /// 払いを始める時の妖精の位置を保持する。手元から弧の始点へ寄せる起点になる。
    /// </summary>
    private readonly Vector3 _from;
    /// <summary>
    /// 到着通知を済ませたかを保持する。到着は1回だけ通知する。
    /// </summary>
    private bool _arrived;

    /// <summary>
    /// 発射を受けられるかを取得する。払い中は受けない。
    /// </summary>
    public bool IsAvailable => false;

    /// <summary>
    /// 横薙ぎの軌跡と、払いの起点を受け取る。
    /// </summary>
    /// <param name = "flight">弧と判定を持つ横薙ぎの軌跡</param>
    /// <param name = "from">払いを始める時の妖精の位置</param>
    internal SweepFairyFlightPhase(SweepFairyFlight flight, Vector3 from) {

        _flight = flight;
        _from = from;

    }

    /// <summary>
    /// 手元から弧の始点へ集まり、弧の上を進めて爪の接触を判定する。終わると帰還へ移る。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数（払いは経過時刻で進める）</param>
    public void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds) {

        float elapsed = body.PhaseElapsed;
        float t = Math.Clamp((elapsed - _flight.EntrySeconds) / _flight.Seconds, 0.0f, 1.0f);
        Vector3 point = _flight.PointAt(t, body);
        // 弧の始点へ着くまでは、手元から始点へなめらかに寄せる。
        if (elapsed < _flight.EntrySeconds) {

            float entry = Math.Clamp(elapsed / _flight.EntrySeconds, 0.0f, 1.0f);
            body.SetPosition(Vector3.Lerp(_from, point, GameMath.SmoothStep(entry)));
            return;

        }

        body.SetPosition(point);
        _flight.Move(point);
        // 到着は弧の途中で、対象へ届く時刻を過ぎた最初のFrameに1回だけ通知する。
        if (elapsed >= _flight.ArriveSeconds && !_arrived) {

            _arrived = true;
            _flight.OnArrive();

        }

        if (t >= 1.0f) {

            // 払いの終わりに判定を解放し、命中点を通り抜けてから戻る帰還へ移る。
            _flight.Release();
            body.EnterPhase(new ReturnFairyFlightPhase(point, point + Vector3.UnitY * body.PassDistance, body.ReturnSeconds));
            body.SendArriveFlag();

        }

    }
    /// <summary>
    /// 払いの途中で取り消された時に、判定を解放する。
    /// </summary>
    public void Cancel() {

        _flight.Release();

    }

}
