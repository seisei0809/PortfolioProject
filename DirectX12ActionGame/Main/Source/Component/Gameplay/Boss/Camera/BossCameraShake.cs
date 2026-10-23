using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 描画Frame数に依存せず、注視点を保った視点の揺れを計算する。
/// </summary>
internal static class BossCameraShake {

    /// <summary>
    /// 基準構図を変更せず、その画面の右・上方向へ現在時刻の振動を加える。
    /// </summary>
    /// <param name="view">揺れを蓄積しない基準の構図</param>
    /// <param name="elapsed">開始からの実秒数</param>
    /// <param name="amplitude">最大振幅（m）</param>
    /// <param name="frequency">基準周波数（Hz）</param>
    /// <returns>注視点を保ち、視点だけを揺らした構図</returns>
    internal static CameraView Apply(CameraView view, float elapsed, float amplitude, float frequency) {

        Vector3 forward = Vector3.Normalize(view.LookAt - view.Position);
        GameMath.BasisFromForward(forward, out Vector3 right, out Vector3 up);
        float phase = elapsed * frequency * MathF.Tau;
        float x = (MathF.Sin(phase) + MathF.Sin(phase * 1.4f)) * 0.5f;
        float y = (MathF.Sin(phase * 1.7f) + MathF.Sin(phase * 2.3f)) * 0.5f;
        return view with { Position = view.Position + (right * x + up * y) * amplitude };

    }

}
