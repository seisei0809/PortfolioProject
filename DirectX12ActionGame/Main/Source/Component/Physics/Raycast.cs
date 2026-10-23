using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Native;
using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Raycastの1Hit分のPosition、Normal、Distance、Collision IDを保持する。
/// </summary>
public readonly record struct RaycastHit(Vector3 Position, Vector3 Normal, float Distance, uint CollisionId);
/// <summary>
/// 他Componentから1本ずつRayを発射するためのPhysX Scene Query設定を保持する。
/// </summary>
[SceneComponent("Raycast")]
public sealed class Raycast : Component {

    /// <summary>
    /// Query Collision Layerを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionLayer = PhysicsCollisionLayers.Default;
    /// <summary>
    /// Query Collision Maskを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionMask = PhysicsCollisionLayers.All;
    /// <summary>
    /// Query Collision IDを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionId = 0;
    /// <summary>
    /// Queryで無視するCollision ID bit列を保持する。
    /// </summary>
    [SerializeField]
    private uint ignoredCollisionIds = 0;
    /// <summary>
    /// Trigger ShapeをHit対象に含めるかを保持する。
    /// </summary>
    [SerializeField]
    private bool hitTriggers = false;
    /// <summary>
    /// Static ActorをHit対象に含めるかを保持する。
    /// </summary>
    [SerializeField]
    private bool hitStatic = true;
    /// <summary>
    /// Dynamic / Kinematic ActorをHit対象に含めるかを保持する。
    /// </summary>
    [SerializeField]
    private bool hitDynamic = true;

    /// <summary>
    /// 指定OriginからDirectionへRayを発射し、最も近いBlocking Hitを返す。
    /// RayのOrigin / Direction / Distanceは呼出し側Componentが1本ごとに指定する。
    /// </summary>
    /// <param name = "origin">Ray Origin</param>
    /// <param name = "direction">Ray Direction。内部でNormalizeする。</param>
    /// <param name = "distance">Ray Maximum Distance</param>
    /// <param name = "hit">Hit時のPosition、Normal、Distance、Collision ID</param>
    /// <returns>Hitした場合はtrueを返す。</returns>
    public bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit) {

        if (!IsFinite(origin) || !IsFinite(direction) || !float.IsFinite(distance) || distance <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(distance), "Raycast origin/direction must be finite and distance must be positive.");

        }

        SettingsValidation.Require(PhysicsCollisionLayers.IsValid(collisionLayer), "Raycast.collisionLayer", "gameplay layer range required");
        SettingsValidation.Require(PhysicsCollisionLayers.IsValid(collisionMask), "Raycast.collisionMask", "gameplay layer range required");

        float directionLengthSquared = direction.LengthSquared();
        if (!float.IsFinite(directionLengthSquared) || directionLengthSquared <= float.Epsilon) {

            throw new ArgumentException("Raycast direction must have a non-zero length.", nameof(direction));

        }

        Vector3 normalizedDirection = direction / MathF.Sqrt(directionLengthSquared);
        (bool Hit, Vector3 Position, Vector3 Normal, float Distance, uint CollisionId) result = Core.RaycastPhysics(new PhysicsRay() { Origin = origin, Direction = normalizedDirection, Distance = distance, CollisionLayer = collisionLayer, CollisionMask = collisionMask, CollisionId = collisionId, IgnoredCollisionIds = ignoredCollisionIds, HitTriggers = hitTriggers, HitStatic = hitStatic, HitDynamic = hitDynamic });
        hit = result.Hit ? new RaycastHit(result.Position, result.Normal, result.Distance, result.CollisionId) : default;
        return result.Hit;

    }

    /// <summary>
    /// Vector3の全成分が有限値かを判定する。
    /// </summary>
    /// <param name = "value">確認するVector</param>
    /// <returns>全成分が有限値ならtrueを返す。</returns>
    private static bool IsFinite(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);

}
