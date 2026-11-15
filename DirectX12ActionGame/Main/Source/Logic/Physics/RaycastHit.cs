using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Raycastの1Hit分のPosition、Normal、Distance、Collision IDを保持する。
/// </summary>
public readonly record struct RaycastHit(Vector3 Position, Vector3 Normal, float Distance, uint CollisionId) {

    /// <summary>
    /// 命中したBodyのGameObjectを取得する。Native側だけで生成されたBodyではnull。
    /// </summary>
    public GameObject? GameObject { get; init; }

}
