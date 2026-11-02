using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの周りを回る妖精の周回の調整値。Sceneの値を、周回の中心を求める時にまとめて渡す。
/// </summary>
internal readonly record struct FairyOrbitSettings {

    /// <summary>
    /// 周回の半径を取得する。
    /// </summary>
    public required float Radius { get; init; }
    /// <summary>
    /// 1秒あたりの周回数を取得する。
    /// </summary>
    public required float Frequency { get; init; }
    /// <summary>
    /// 周回の開始角度（度）を取得する。複数の妖精が同じ動きにならないようにずらす。
    /// </summary>
    public required float PhaseDegrees { get; init; }
    /// <summary>
    /// Playerの足元から見た周回の中心（右・上・前）を取得する。
    /// </summary>
    public required Vector3 Offset { get; init; }

}
