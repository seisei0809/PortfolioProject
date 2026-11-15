namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ショットの進み（0〜1）へ、指定した速さの変化を掛ける。
/// </summary>
internal static class CinematicEasing {

    /// <summary>
    /// 進みへ速さの変化を掛けた値を返す。
    /// </summary>
    /// <param name="ease">速さの変化の種類</param>
    /// <param name="t">0から1の進み</param>
    /// <returns>0から1の補間に使う値</returns>
    internal static float Apply(CinematicEase ease, float t) {

        t = Math.Clamp(t, 0.0f, 1.0f);
        return ease switch {

            CinematicEase.Linear => t,
            CinematicEase.EaseIn => t * t * t,
            CinematicEase.EaseOut => 1.0f - MathF.Pow(1.0f - t, 3.0f),
            CinematicEase.Snap => 1.0f - MathF.Pow(1.0f - t, 6.0f),
            _ => GameMath.SmoothStep(t)

        };

    }
    /// <summary>
    /// 前の構図からの動きの速度を、合流の始めに引き継ぐかを返す。始めがゆっくりの曲線だけが引き継げる。
    /// 始めから速く動く曲線へ速度を足すと、合流の直後に行き過ぎるため。
    /// </summary>
    /// <param name="ease">速さの変化の種類</param>
    /// <returns>引き継ぐ場合はtrue</returns>
    internal static bool CarriesVelocity(CinematicEase ease) => ease == CinematicEase.Smooth;

}
