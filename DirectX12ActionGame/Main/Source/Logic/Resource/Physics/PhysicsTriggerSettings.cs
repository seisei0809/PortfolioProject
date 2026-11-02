using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Triggerに使う基本形状。値はNativeの公開列挙値に対応する。
/// </summary>
public enum PhysicsShape {

    Box = 0,
    Capsule = 1,
    Sphere = 2,
    Cylinder = 3

}

/// <summary>
/// TriggerのFilterとDebug Draw設定。
/// </summary>
public sealed class PhysicsTriggerSettings {

    /// <summary>
    /// 衝突Layerを取得または設定する。
    /// </summary>
    public uint CollisionLayer { get; set; } = (uint)CorePhysicsCollisionLayers.CorePhysicsCollisionLayers_Default;
    /// <summary>
    /// 衝突対象Maskを取得または設定する。
    /// </summary>
    public uint CollisionMask { get; set; } = (uint)CorePhysicsCollisionLayers.CorePhysicsCollisionLayers_All;
    /// <summary>
    /// 実体のデバッグ線を表示するかを取得または設定する。
    /// </summary>
    public bool DebugDraw { get; set; } = true;

    /// <summary>
    /// 指定形状のKinematic Trigger用Dataを作る。
    /// </summary>
    /// <param name="shape">基本形状</param>
    /// <returns>Nativeへ渡すData</returns>
    internal CorePhysicsBodyData CreateData(PhysicsShape shape) {

        if (!Enum.IsDefined(shape)) {

            throw new ArgumentOutOfRangeException(nameof(shape), "指定された値が許容範囲外です。");

        }
        CorePhysicsBodyData data = new() {

            bodyType = CorePhysicsBodyType.CorePhysicsBodyType_Kinematic,
            shapeType = (CorePhysicsShapeType)shape,
            density = 1.0f,
            isTrigger = 1,
            disableGravity = 1,
            debugDraw = DebugDraw ? 1 : 0,
            collisionLayer = CollisionLayer,
            collisionMask = CollisionMask,
            solverPositionIterations = 4,
            solverVelocityIterations = 1

        };
        data.size[0] = data.size[1] = data.size[2] = 1.0f;
        return data;

    }

}
