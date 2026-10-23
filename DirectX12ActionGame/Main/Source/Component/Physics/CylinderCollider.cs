using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Yを高さ、XZの小さい方を直径とするPhysX Cylinder。
/// </summary>
[SceneComponent("CylinderCollider")]
public sealed class CylinderCollider : PhysicsCollider {

    /// <summary>
    /// Nativeの円柱形状を取得する。
    /// </summary>
    internal override CorePhysicsShapeType ShapeType => CorePhysicsShapeType.CorePhysicsShapeType_Cylinder;

}
