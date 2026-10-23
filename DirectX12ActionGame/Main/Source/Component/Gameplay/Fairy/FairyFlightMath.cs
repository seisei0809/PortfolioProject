using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の飛行と周回で共有する座標変換と補間の式をまとめる。
/// </summary>
internal static class FairyFlightMath {

    /// <summary>
    /// 周回の角度（ラジアン）を求める。時間・周波数・位相から1つの角度を作る。
    /// </summary>
    /// <param name = "input">周回の中心を求める入力</param>
    /// <returns>周回の角度（ラジアン）</returns>
    internal static float OrbitAngle(FairyHomeInput input) => input.Time * input.Orbit.Frequency * MathF.PI * 2.0f + GameMath.DegreesToRadians(input.Orbit.PhaseDegrees);
    /// <summary>
    /// Playerから見た右・上・前の値をWorldの向きへ変換する。
    /// </summary>
    /// <param name = "forward">Playerの正面の向き</param>
    /// <param name = "local">Playerから見た右・上・前の値</param>
    /// <returns>Worldの向きのベクトル</returns>
    internal static Vector3 LocalToWorld(Vector3 forward, Vector3 local) {

        Vector3 right = GameMath.RightOf(forward);
        return right * local.X + Vector3.UnitY * local.Y + forward * local.Z;

    }

}
