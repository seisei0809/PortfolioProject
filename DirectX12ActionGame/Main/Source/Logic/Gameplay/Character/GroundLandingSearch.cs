using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中や足場の外にいるキャラクターを下ろす、最寄りの床の点を探す。
/// 真上から真下へRayを下ろし、当たらなければ足元を中心に円周上へ等間隔に並べたRayを、半径を広げながら下ろしていく。
/// 床の縁にかからないよう、見つけた点の周りも床が続いているものだけを使う。
/// </summary>
internal static class GroundLandingSearch {

    /// <summary>
    /// 1つの円に並べるRayの本数。
    /// </summary>
    private const int RaysPerRing = 8;

    /// <summary>
    /// 足元の真下か、足元を囲む円の上で、最初に見つかる床の点を返す。同じ円で複数見つかれば、足元の高さに一番近い床を選ぶ。
    /// </summary>
    /// <param name="probe">足元のWorld位置と下へ探す距離から床の高さを返す関数（キャラクターの地形の検索条件）</param>
    /// <param name="feet">探す中心にする足元のWorld位置</param>
    /// <param name="search">探す高さ・範囲・縁からの距離</param>
    /// <returns>着地させる足元のWorld位置。範囲の中に床が無ければnull</returns>
    internal static Vector3? Find(Func<Vector3, float, float?> probe, Vector3 feet, GroundLandingSettings search) {

        GroundSupportQuery support = new(probe);
        if (Probe(probe, support, feet.X, feet.Z, search) is float below) {

            return new Vector3(feet.X, below, feet.Z);

        }

        // 真下に床が無ければ、円周上のRayを、半径を広げながら試す。
        for (float radius = search.RadiusStep; radius <= search.MaximumRadius; radius += search.RadiusStep) {

            Vector3? best = null;
            for (int index = 0; index < RaysPerRing; ++index) {

                float angle = MathF.Tau * index / RaysPerRing;
                float x = feet.X + MathF.Cos(angle) * radius;
                float z = feet.Z + MathF.Sin(angle) * radius;
                if (Probe(probe, support, x, z, search) is float ground
                    && (best is not Vector3 current || MathF.Abs(ground - feet.Y) < MathF.Abs(current.Y - feet.Y))) {

                    best = new Vector3(x, ground, z);

                }

            }
            if (best is not null) {

                return best;

            }

        }
        return null;

    }
    /// <summary>
    /// 指定した水平位置の上空から真下へRayを下ろし、縁から離れた床の高さを返す。
    /// </summary>
    /// <param name="probe">床の高さを返す関数</param>
    /// <param name="support">縁を調べる問い合わせ</param>
    /// <param name="x">Rayを下ろすX座標</param>
    /// <param name="z">Rayを下ろすZ座標</param>
    /// <param name="search">探す高さ・範囲・縁からの距離</param>
    /// <returns>床の高さ。床が無いか、縁に近すぎればnull</returns>
    private static float? Probe(Func<Vector3, float, float?> probe, GroundSupportQuery support, float x, float z, GroundLandingSettings search) {

        if (probe(new Vector3(x, search.ProbeTop, z), search.ProbeDepth) is not float ground) {

            return null;

        }
        return support.Supports(new Vector3(x, ground, z), search.EdgeMargin, search.HeightTolerance) ? ground : null;

    }

}

/// <summary>
/// 最寄りの床を探す時の、Rayを下ろす高さと範囲、縁から離す距離。
/// </summary>
/// <param name="ProbeTop">Rayを下ろし始める高さ（World）。全ての足場の上面より高くする</param>
/// <param name="ProbeDepth">ProbeTopから下へ探す距離（m）</param>
/// <param name="RadiusStep">円の半径を広げる間隔（m）</param>
/// <param name="MaximumRadius">探す円の半径の上限（m）</param>
/// <param name="EdgeMargin">床の縁から離す距離（m）</param>
/// <param name="HeightTolerance">縁の確認で同じ床とみなす高さの差（m）</param>
internal readonly record struct GroundLandingSettings(float ProbeTop, float ProbeDepth, float RadiusStep, float MaximumRadius,
    float EdgeMargin, float HeightTolerance);
