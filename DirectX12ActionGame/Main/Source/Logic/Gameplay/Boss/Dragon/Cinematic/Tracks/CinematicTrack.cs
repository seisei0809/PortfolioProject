namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の台本の1種類の項目（経路・アニメーション・音など）を再生する部品の基底。
/// 再生する側は区間を渡すだけで、項目の種類を知らない。
/// </summary>
internal abstract class CinematicTrack {

    /// <summary>
    /// 区間（from、to]の項目を再生する。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal abstract void Advance(float from, float to);
    /// <summary>
    /// 演出で一時的に変えた物を戻す。既定では何もしない。
    /// </summary>
    internal virtual void Stop() {

    }

}
