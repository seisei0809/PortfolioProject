using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;
/// <summary>
/// 着地可能な床に結び付いた実際の接地点と、渡された一覧での番号を保持する。
/// </summary>
internal readonly record struct LandingSurfacePoint(Vector3 Position, GameObject Surface, int SurfaceIndex);
