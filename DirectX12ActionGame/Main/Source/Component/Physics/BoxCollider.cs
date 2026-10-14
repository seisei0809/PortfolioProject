using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Rigidbodyが使用するBox ShapeのSizeとCollision設定を保持する。
/// </summary>
[SceneComponent("BoxCollider")]
public sealed class BoxCollider : PhysicsCollider {

    /// <summary>
    /// Shape Typeを取得する。
    /// </summary>
    internal override CorePhysicsShapeType ShapeType => CorePhysicsShapeType.CorePhysicsShapeType_Box;

}
