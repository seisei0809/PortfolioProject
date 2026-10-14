using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動・Lock-on・属性変更の不変な意図。
/// </summary>
internal sealed record PlayerInputSnapshot(Vector3 Movement, bool ToggleLockOn, string? ElementId);
