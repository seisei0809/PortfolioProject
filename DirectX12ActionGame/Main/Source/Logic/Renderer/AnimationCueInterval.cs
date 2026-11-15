namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Clip内の時刻の進みを保持し、Loopの折り返しを含めて印の通過を調べる。
/// </summary>
/// <param name="From">前回のClip内秒</param>
/// <param name="To">今回のClip内秒</param>
internal readonly record struct AnimationCueInterval(double From, double To) {

    /// <summary>
    /// 指定した印を今回の更新で通ったかを返す。
    /// </summary>
    /// <param name="time">Clip内の印の秒数</param>
    /// <returns>今回通った場合はtrue</returns>
    internal bool Crossed(double time) => To >= From ? time > From && time <= To : time > From || time <= To;

}
