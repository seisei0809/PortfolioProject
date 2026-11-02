using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Hover区間の飛行を進める状態。状態を持たないため共有Instanceを使う。
/// </summary>
internal sealed class HoverFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// 発射を受けられるかを取得する。
    /// </summary>
    public bool IsAvailable => true;

    /// <summary>
    /// 状態を持たない共有Instanceを取得する。
    /// </summary>
    internal static HoverFairyFlightPhase Instance { get; } = new();

    /// <summary>
    /// 周回位置へ追従する。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    public void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds) {

        body.Follow(home, deltaSeconds);

    }
    /// <summary>
    /// 取り消す資源がないため何もしない。
    /// </summary>
    public void Cancel() {

    }

}
