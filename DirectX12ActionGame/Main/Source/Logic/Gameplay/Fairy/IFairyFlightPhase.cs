using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の飛行区間ごとの状態と更新を定義する。区間が自分の経過と一時的な所有を持つ。
/// </summary>
internal interface IFairyFlightPhase {

    /// <summary>
    /// 新しい発射を受けられる区間かを取得する。
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// この区間の飛行を進める。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds);

    /// <summary>
    /// 区間を途中で取り消し、この区間が持つ一時的な資源を解放する。
    /// </summary>
    void Cancel();

}
