using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// カメラが居てよい闘技場の円を表す。壁の外や壁の向こうへ回り込まないよう、位置を円の内側へ寄せる。
/// </summary>
internal sealed class ClashArenaLimit {

    /// <summary>
    /// 壁際で寄せる時、注視点から位置までの線分のどこまでを残す最小の割合。これより手前へは寄せない。
    /// </summary>
    private const float MinimumPullRatio = 0.15f;
    /// <summary>
    /// カメラを収める円の中心を保持する。
    /// </summary>
    private readonly Vector3 _center;
    /// <summary>
    /// Cameraが居てよい、闘技場の中心からの水平距離（m）を保持する。
    /// </summary>
    private readonly float _radius;

    /// <summary>
    /// 円の中心と半径を受け取る。
    /// </summary>
    /// <param name="center">闘技場の中心</param>
    /// <param name="radius">Cameraが居てよい水平距離（m）</param>
    internal ClashArenaLimit(Vector3 center, float radius) {

        _center = center;
        _radius = radius;

    }
    /// <summary>
    /// 位置が円の外にあるかを返す。
    /// </summary>
    /// <param name="position">World位置</param>
    /// <returns>円の外ならtrue</returns>
    internal bool IsOutside(Vector3 position) => HorizontalRadius(position) > _radius;
    /// <summary>
    /// 位置が闘技場の外へ出ないように、注視点へ向けて手前に寄せる。壁の向こうの景色や壁そのものがカメラの前を塞がない。
    /// </summary>
    /// <param name="position">希望するカメラ位置</param>
    /// <param name="look">注視点</param>
    /// <returns>闘技場の内側に収めたカメラ位置</returns>
    internal Vector3 KeepInside(Vector3 position, Vector3 look) {

        if (HorizontalRadius(position) <= _radius) {

            return position;

        }

        // 注視点から位置までの水平な線分と、半径_radiusの円の交点を求め、そこまで寄せる。
        Vector2 from = new(look.X - _center.X, look.Z - _center.Z);
        Vector2 delta = new(position.X - look.X, position.Z - look.Z);
        float a = Vector2.Dot(delta, delta);
        float b = 2.0f * Vector2.Dot(from, delta);
        float c = Vector2.Dot(from, from) - _radius * _radius;
        float discriminant = b * b - 4.0f * a * c;
        float t = a > 1.0e-6f && discriminant >= 0.0f ? (-b + MathF.Sqrt(discriminant)) / (2.0f * a) : 0.0f;
        return look + (position - look) * Math.Clamp(t, MinimumPullRatio, 1.0f);

    }
    /// <summary>
    /// 闘技場の中心からの水平距離を返す。
    /// </summary>
    /// <param name="position">World位置</param>
    /// <returns>水平距離（m）</returns>
    internal float HorizontalRadius(Vector3 position) => GameMath.Flat(position - _center).Length();

}
