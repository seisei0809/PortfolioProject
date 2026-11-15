namespace Seisei3DActionGame.Physics;

/// <summary>
/// 形状の問い合わせで対象にする層・個体・剛体の種類を保持する。
/// </summary>
public readonly record struct PhysicsQueryFilter {

    /// <summary>
    /// 問い合わせ側のレイヤーを取得する。
    /// </summary>
    public uint CollisionLayer { get; init; } = PhysicsCollisionLayers.Default;
    /// <summary>
    /// 調べる相手のレイヤーを取得する。
    /// </summary>
    public uint CollisionMask { get; init; } = PhysicsCollisionLayers.All;
    /// <summary>
    /// 問い合わせ側の個体ビットを取得する。
    /// </summary>
    public uint CollisionId { get; init; }
    /// <summary>
    /// 除外する個体ビットを取得する。
    /// </summary>
    public uint IgnoredCollisionIds { get; init; }
    /// <summary>
    /// Triggerを含めるかを取得する。
    /// </summary>
    public bool HitTriggers { get; init; }
    /// <summary>
    /// 静止物を含めるかを取得する。
    /// </summary>
    public bool HitStatic { get; init; } = true;
    /// <summary>
    /// DynamicとKinematicを含めるかを取得する。
    /// </summary>
    public bool HitDynamic { get; init; } = true;

    /// <summary>
    /// 個体を除外せず、全レイヤーの非Triggerを対象にする。
    /// </summary>
    public PhysicsQueryFilter() {

    }

}
