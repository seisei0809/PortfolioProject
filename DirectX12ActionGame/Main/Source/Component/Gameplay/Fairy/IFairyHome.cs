using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精が待機中に回る中心の決め方（Playerの周回・接点の周回・接点への流れ込み）を表す。
/// </summary>
internal interface IFairyHome {

    /// <summary>
    /// 流れ込みのように、追従の位置を経路へなめらかに移す必要があるかを取得する。
    /// </summary>
    bool BlendsIntoPath { get; }

    /// <summary>
    /// この時刻の周回位置を求める。
    /// </summary>
    /// <param name = "input">時刻・所有者の位置と向き・周回の調整値</param>
    /// <returns>周回位置</returns>
    Vector3 Evaluate(FairyHomeInput input);

}
