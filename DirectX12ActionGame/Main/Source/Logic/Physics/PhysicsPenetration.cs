using System.Numerics;
using System.Runtime.InteropServices;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// 重なる相手からカプセルを離す方向・距離と、相手の識別子を保持する。
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly struct PhysicsPenetration {

    /// <summary>
    /// カプセルを離すWorld方向を保持する。長さ1。
    /// </summary>
    public readonly Vector3 Direction;
    /// <summary>
    /// この方向に必要な移動距離を保持する。
    /// </summary>
    public readonly float Depth;
    /// <summary>
    /// 接触面上のWorld位置を保持する。
    /// </summary>
    public readonly Vector3 Position;
    /// <summary>
    /// 相手の個体ビットを保持する。
    /// </summary>
    public readonly uint CollisionId;
    /// <summary>
    /// 形状全体の最小解消量なら1、個別の接触面なら0を保持する。
    /// </summary>
    public readonly uint MinimumTranslation;
    /// <summary>
    /// 相手の所有者を表す識別子を保持する。
    /// </summary>
    public readonly ulong UserId;

    /// <summary>
    /// 形状全体の重なりを解消する最小移動量かを取得する。
    /// </summary>
    public bool IsMinimumTranslation => MinimumTranslation != 0;

}
