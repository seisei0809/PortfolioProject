using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の飛行区間ごとの更新を定義する。
/// </summary>
internal interface IFairyFlightPhase {

    /// <summary>
    /// 新しい発射を受けられる区間かを取得する。
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// この区間の飛行を進める。
    /// </summary>
    /// <param name = "flight">飛行部品</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数</param>
    void Tick(FairyCompanion flight, Vector3 home, float deltaSeconds);

}

