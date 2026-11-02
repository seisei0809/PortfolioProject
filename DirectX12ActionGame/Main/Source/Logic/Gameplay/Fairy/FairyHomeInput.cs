using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 周回の中心を求めるための、この時点の時刻・所有者の位置と向き・周回の調整値をまとめた値。
/// </summary>
internal readonly record struct FairyHomeInput {

    /// <summary>
    /// 周回の経過秒数を取得する。
    /// </summary>
    public required float Time { get; init; }
    /// <summary>
    /// 所有者のWorld位置を取得する。
    /// </summary>
    public required Vector3 OwnerPosition { get; init; }
    /// <summary>
    /// 所有者の正面の向きを取得する。
    /// </summary>
    public required Vector3 OwnerForward { get; init; }
    /// <summary>
    /// 周回の調整値を取得する。
    /// </summary>
    public required FairyOrbitSettings Orbit { get; init; }

}
