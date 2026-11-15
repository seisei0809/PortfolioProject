namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 再生開始・Seek・Loopを区別し、音などの印を一度だけ通過させる時計を保持する。
/// </summary>
internal sealed class AnimationCueCursor {

    /// <summary>
    /// 前回の再生開始番号を保持する。
    /// </summary>
    private int revision = -1;
    /// <summary>
    /// 前回確認したClip内秒を保持する。
    /// </summary>
    private double previous;

    /// <summary>
    /// NativeのClip時計から今回の通過範囲を作る。
    /// </summary>
    /// <param name="currentRevision">開始またはSeekの番号</param>
    /// <param name="startTime">その開始またはSeekで指定された秒</param>
    /// <param name="clock">現在のClip時計</param>
    /// <returns>今回調べる時刻範囲</returns>
    internal AnimationCueInterval Advance(int currentRevision, double startTime, AnimationClock clock) {

        double from = revision == currentRevision ? previous : Math.Min(startTime, clock.TimeSeconds) - 0.000001;
        revision = currentRevision;
        previous = clock.TimeSeconds;
        return new AnimationCueInterval(from, clock.TimeSeconds);

    }
    /// <summary>
    /// 次の有効なClipを新しい開始として扱う。
    /// </summary>
    internal void Reset() => revision = -1;

}
