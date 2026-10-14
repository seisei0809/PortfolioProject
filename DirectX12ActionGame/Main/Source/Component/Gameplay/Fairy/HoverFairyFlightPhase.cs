using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Hover区間の飛行を進める状態。
/// </summary>
internal sealed class HoverFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// 状態を持たない共有Instanceを取得する。
    /// </summary>
    internal static HoverFairyFlightPhase Instance { get; } = new();

    /// <summary>
    /// 発射を受けられるかを取得する。
    /// </summary>
    public bool IsAvailable => true;

    /// <summary>
    /// この飛行区間の更新を行う。
    /// </summary>
    /// <param name = "flight">飛行部品</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    public void Tick(FairyCompanion flight, Vector3 home, float deltaSeconds) {

        flight.Follow(home, deltaSeconds);

    }

}

