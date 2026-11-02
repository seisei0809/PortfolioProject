using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 移動とLock-onの不変な意図。属性は出撃前に確定する。
/// </summary>
internal sealed record PlayerInputSnapshot(Vector3 Movement, bool ToggleLockOn);
