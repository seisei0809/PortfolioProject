using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Rigidbodyが使用するCapsule ShapeのSizeとCollision設定を保持する。
/// </summary>
[SceneComponent("CapsuleCollider")]
public sealed class CapsuleCollider : PhysicsCollider {

    /// <summary>
    /// Shape Typeを取得する。
    /// </summary>
    internal override CorePhysicsShapeType ShapeType => CorePhysicsShapeType.CorePhysicsShapeType_Capsule;

    /// <summary>
    /// CapsuleColliderを初期化する。
    /// </summary>
    public CapsuleCollider() {

        SetDefaultSize([1.0f, 2.0f, 1.0f]);

    }

}
