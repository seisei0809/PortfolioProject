using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 爪のFrame間の線分と被弾形状の接触を、Native Resourceなしで計算する。
/// </summary>
internal static class CombatSweepGeometry {

    /// <summary>
    /// 線分と太さの分だけ広げたBoxの最初の接触を求める。
    /// </summary>
    /// <param name = "from">Box Local空間の始点</param>
    /// <param name = "to">Box Local空間の終点</param>
    /// <param name = "extents">太さを含むBoxの半径</param>
    /// <param name = "fraction">線分上の最初の接触率</param>
    /// <returns>接触している場合はtrue</returns>
    internal static bool Box(Vector3 from, Vector3 to, Vector3 extents, out float fraction) {

        float enter = 0.0f;
        float exit = 1.0f;
        Vector3 direction = to - from;
        for (int axis = 0; axis < 3; ++axis) {

            // 軸ごとのBox内区間を重ねる。軸に平行な線分は内外だけで判定する。
            if (MathF.Abs(direction[axis]) <= float.Epsilon) {

                if (MathF.Abs(from[axis]) > extents[axis]) {

                    fraction = 0.0f;
                    return false;

                }

                continue;

            }

            float first = (-extents[axis] - from[axis]) / direction[axis];
            float second = (extents[axis] - from[axis]) / direction[axis];
            enter = MathF.Max(enter, MathF.Min(first, second));
            exit = MathF.Min(exit, MathF.Max(first, second));
            if (enter > exit) {

                fraction = 0.0f;
                return false;

            }

        }

        fraction = enter;
        return true;

    }
    /// <summary>
    /// 線分とY軸Capsuleの最初の接触を、円柱と両端の球に分けて求める。
    /// </summary>
    /// <param name = "from">Capsule Local空間の始点</param>
    /// <param name = "to">Capsule Local空間の終点</param>
    /// <param name = "radius">爪の太さを含むCapsule半径</param>
    /// <param name = "halfHeight">円柱部分の高さの半分</param>
    /// <param name = "fraction">線分上の最初の接触率</param>
    /// <returns>接触している場合はtrue</returns>
    internal static bool Capsule(Vector3 from, Vector3 to, float radius, float halfHeight, out float fraction) {

        Vector3 nearest = new(0.0f, Math.Clamp(from.Y, -halfHeight, halfHeight), 0.0f);
        if (Vector3.DistanceSquared(from, nearest) <= radius * radius) {

            fraction = 0.0f;
            return true;

        }

        Vector3 direction = to - from;
        float best = float.PositiveInfinity;
        float a = direction.X * direction.X + direction.Z * direction.Z;
        float b = from.X * direction.X + from.Z * direction.Z;
        float c = from.X * from.X + from.Z * from.Z - radius * radius;
        float discriminant = b * b - a * c;
        if (a > float.Epsilon && discriminant >= 0.0f) {

            float root = MathF.Sqrt(discriminant);
            for (int index = 0; index < 2; ++index) {

                float candidate = (-b + (index == 0 ? -root : root)) / a;
                float height = from.Y + direction.Y * candidate;
                if (candidate >= 0.0f && candidate <= 1.0f && MathF.Abs(height) <= halfHeight) {

                    best = MathF.Min(best, candidate);

                }

            }

        }

        // Capsuleの上下の球を含め、線分上で最も早い入口を選ぶ。
        best = MathF.Min(best, SphereEntry(from - Vector3.UnitY * halfHeight, direction, radius));
        best = MathF.Min(best, SphereEntry(from + Vector3.UnitY * halfHeight, direction, radius));
        fraction = best;
        return float.IsFinite(best);

    }

    /// <summary>
    /// 原点を中心にした球へ線分が入る割合を求める。
    /// </summary>
    /// <param name = "from">球の中心からの始点</param>
    /// <param name = "direction">終点から始点を引いた線分</param>
    /// <param name = "radius">球の半径</param>
    /// <returns>入口の割合。接触しなければ正の無限大</returns>
    private static float SphereEntry(Vector3 from, Vector3 direction, float radius) {

        float a = direction.LengthSquared();
        float b = Vector3.Dot(from, direction);
        float c = from.LengthSquared() - radius * radius;
        if (c <= 0.0f) {

            return 0.0f;

        }

        float discriminant = b * b - a * c;
        if (a <= float.Epsilon || discriminant < 0.0f) {

            return float.PositiveInfinity;

        }

        float entry = (-b - MathF.Sqrt(discriminant)) / a;
        return entry >= 0.0f && entry <= 1.0f ? entry : float.PositiveInfinity;

    }

}
