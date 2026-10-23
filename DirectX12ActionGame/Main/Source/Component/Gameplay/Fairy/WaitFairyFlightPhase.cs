using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 発射の遅れを待つ区間。待ちの間は周回位置へ追従し、待ちが終わったら軌跡の発射へ移る。
/// </summary>
internal sealed class WaitFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// 待ちの後に発射する1体分の軌跡を保持する。
    /// </summary>
    private readonly IFairyFlight _flight;
    /// <summary>
    /// 飛び出すまでの待ち秒数を保持する。
    /// </summary>
    private readonly float _delaySeconds;

    /// <summary>
    /// 発射を受けられるかを取得する。待ち中は受けない。
    /// </summary>
    public bool IsAvailable => false;

    /// <summary>
    /// 待ちの秒数と発射する軌跡を受け取る。
    /// </summary>
    /// <param name = "flight">待ちの後に発射する1体分の軌跡</param>
    /// <param name = "delaySeconds">飛び出すまでの待ち秒数</param>
    internal WaitFairyFlightPhase(IFairyFlight flight, float delaySeconds) {

        _flight = flight;
        _delaySeconds = delaySeconds;

    }

    /// <summary>
    /// 周回位置へ追従し、待ちが終わったら発射へ移る。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    public void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds) {

        body.Follow(home, deltaSeconds);
        if (body.PhaseElapsed >= _delaySeconds) {

            body.BeginFlight(_flight);

        }

    }
    /// <summary>
    /// 待ちの間に取り消された時、軌跡が持つ判定を解放する。
    /// </summary>
    public void Cancel() {

        _flight.Release();

    }

}
