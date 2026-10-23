using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// 全寸法の最小成分を直径として使うPhysX Sphere。
/// </summary>
[SceneComponent("SphereCollider")]
public sealed class SphereCollider : PhysicsCollider {

    /// <summary>
    /// Nativeの球形状を取得する。
    /// </summary>
    internal override CorePhysicsShapeType ShapeType => CorePhysicsShapeType.CorePhysicsShapeType_Sphere;

}
