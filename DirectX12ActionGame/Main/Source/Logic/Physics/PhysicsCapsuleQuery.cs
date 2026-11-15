using System.Numerics;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// 両端の球の中心と半径、衝突条件でカプセルの問い合わせを指定する。
/// </summary>
public readonly record struct PhysicsCapsuleQuery {

    /// <summary>
    /// 一方の端の球のWorld中心を取得する。
    /// </summary>
    public required Vector3 Point0 { get; init; }
    /// <summary>
    /// もう一方の端の球のWorld中心を取得する。同一点なら球になる。
    /// </summary>
    public required Vector3 Point1 { get; init; }
    /// <summary>
    /// 球と円柱に共通の半径を取得する。
    /// </summary>
    public required float Radius { get; init; }
    /// <summary>
    /// 対象を絞り込む条件を取得する。
    /// </summary>
    public PhysicsQueryFilter Filter { get; init; } = new();

    /// <summary>
    /// 明示しなかった衝突条件へ既定値を設定する。
    /// </summary>
    public PhysicsCapsuleQuery() {

    }

}
