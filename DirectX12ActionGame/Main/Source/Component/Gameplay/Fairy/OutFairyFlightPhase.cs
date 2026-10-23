using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 直線の突撃の行き区間。曲線を評価して位置を進め、到着は曲線の終点で軌跡が処理する。
/// </summary>
internal sealed class OutFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// この突撃の曲線と到着通知を保持する。
    /// </summary>
    private readonly BezierFlight _curve;

    /// <summary>
    /// 発射を受けられるかを取得する。突撃中は受けない。
    /// </summary>
    public bool IsAvailable => false;

    /// <summary>
    /// 曲線と到着通知を受け取る。
    /// </summary>
    /// <param name = "curve">開始済みの曲線と到着通知</param>
    internal OutFairyFlightPhase(BezierFlight curve) {

        _curve = curve;

    }

    /// <summary>
    /// 曲線の経過から位置を求める。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置（突撃中は使わない）</param>
    /// <param name = "deltaSeconds">経過秒数（突撃中は使わない）</param>
    public void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds) {

        body.SetPosition(_curve.Sample(body.PhaseElapsed));

    }
    /// <summary>
    /// 曲線の到着通知を取り消す。
    /// </summary>
    public void Cancel() {

        _curve.Cancel();

    }

}
