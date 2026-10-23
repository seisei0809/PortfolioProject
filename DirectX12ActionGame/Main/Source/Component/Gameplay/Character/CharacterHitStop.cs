namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 命中時にCharacterの行動を止めている残り時間を管理する。
/// </summary>
internal sealed class CharacterHitStop {

    /// <summary>
    /// 行動を止めている残りの秒数を保持する。
    /// </summary>
    private float _remaining;

    /// <summary>
    /// Hit Stop中かを取得する。
    /// </summary>
    internal bool IsStopped => _remaining > 0.0f;
    /// <summary>
    /// Hit Stopを開始する。すでに止まっている場合は長い方を残す。
    /// </summary>
    /// <param name = "seconds">継続する時間の秒数</param>
    /// <returns>止まっていなかった状態から止まり始めた時はtrue</returns>
    internal bool Apply(float seconds) {

        if (seconds <= 0.0f) {

            return false;

        }

        bool wasStopped = IsStopped;
        _remaining = Math.Max(_remaining, seconds);
        return !wasStopped;

    }
    /// <summary>
    /// Hit Stopの残り時間を消費し、このFrameに行動を進める秒数を返す。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <param name = "ended">このFrameで止まりが終わった時はtrue</param>
    /// <returns>Hit Stop中は0、それ以外は経過秒数</returns>
    internal float Consume(float deltaSeconds, out bool ended) {

        ended = false;
        if (_remaining <= 0.0f) {

            return deltaSeconds;

        }

        _remaining -= deltaSeconds;
        if (_remaining <= 0.0f) {

            _remaining = 0.0f;
            ended = true;

        }

        return 0.0f;

    }
    /// <summary>
    /// Hit Stopを通知なしで消す。再戦時に使う。
    /// </summary>
    internal void Clear() => _remaining = 0.0f;

}
