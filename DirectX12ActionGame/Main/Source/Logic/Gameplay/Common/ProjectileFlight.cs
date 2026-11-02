using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 到達率から曲線上の位置を求める共通の飛行部品。
/// </summary>
internal static class ProjectileFlight {

    /// <summary>
    /// 2次Bezierの飛行位置を求める。
    /// </summary>
    /// <param name = "start">曲線の始点</param>
    /// <param name = "control">二次曲線の制御点</param>
    /// <param name = "end">曲線の終点</param>
    /// <param name = "t">曲線上の進行率</param>
    /// <returns>飛行位置</returns>
    internal static Vector3 Quadratic(Vector3 start, Vector3 control, Vector3 end, float t) {

        float u = 1.0f - t;
        return start * (u * u) + control * (2.0f * u * t) + end * (t * t);

    }
    /// <summary>
    /// 3次Bezierの飛行位置を求める。
    /// </summary>
    /// <param name = "start">曲線の始点</param>
    /// <param name = "control1">三次曲線の始点側の制御点</param>
    /// <param name = "control2">三次曲線の終点側の制御点</param>
    /// <param name = "end">曲線の終点</param>
    /// <param name = "t">曲線上の進行率</param>
    /// <returns>飛行位置</returns>
    internal static Vector3 Cubic(Vector3 start, Vector3 control1, Vector3 control2, Vector3 end, float t) {

        float u = 1.0f - t;
        return start * (u * u * u) + control1 * (3.0f * u * u * t) + control2 * (3.0f * u * t * t) + end * (t * t * t);

    }

}
