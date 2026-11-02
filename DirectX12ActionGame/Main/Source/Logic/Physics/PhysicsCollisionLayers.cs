using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Gameplay Physicsで利用できるCollision Layer範囲を公開する。
/// </summary>
public static class PhysicsCollisionLayers {

    /// <summary>
    /// Gameplay Physicsで既定使用するCollision Layerを保持する。
    /// </summary>
    public const uint Default = (uint)CorePhysicsCollisionLayers.CorePhysicsCollisionLayers_Default;
    /// <summary>
    /// Gameplay Physicsで利用できる下位29bitすべてのMaskを保持する。
    /// </summary>
    public const uint All = (uint)CorePhysicsCollisionLayers.CorePhysicsCollisionLayers_All;

    /// <summary>
    /// 指定Layer bit列がGameplay用範囲内か確認する。
    /// </summary>
    /// <param name = "layers">検証するCollision Layer bit列</param>
    /// <returns>Gameplay用範囲内ならtrue</returns>
    public static bool IsValid(uint layers) => (layers & ~All) == 0;

}
