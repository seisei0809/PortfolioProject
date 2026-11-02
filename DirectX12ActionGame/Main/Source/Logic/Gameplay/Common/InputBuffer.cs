namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボタンの押下を一定時間だけ覚えておき、受付開始直前の先行入力も拾えるようにする。
/// </summary>
internal sealed class InputBuffer {

    /// <summary>
    /// 押下を覚えておく秒数を保持する。
    /// </summary>
    private readonly float _bufferSeconds;
    /// <summary>
    /// 覚えている押下の残り秒数を保持する。0以下なら押下なし。
    /// </summary>
    private float _remaining;

    /// <summary>
    /// 消費されていない押下が残っているかを取得する。
    /// </summary>
    internal bool IsPending => _remaining > 0.0f;
    /// <summary>
    /// InputBufferを保持秒数で初期化する。
    /// </summary>
    /// <param name = "bufferSeconds">押下を覚えておく秒数</param>
    internal InputBuffer(float bufferSeconds) {

        if (!float.IsFinite(bufferSeconds) || bufferSeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(bufferSeconds), "指定された値が許容範囲外です。");

        }

        _bufferSeconds = bufferSeconds;

    }
    /// <summary>
    /// このFrameの押下を記録し、保持時間を経過させる。
    /// </summary>
    /// <param name = "pressed">このFrameに新しく押されたか</param>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    internal void Update(bool pressed, float deltaSeconds) {

        _remaining = pressed ? _bufferSeconds : Math.Max(0.0f, _remaining - deltaSeconds);

    }
    /// <summary>
    /// 押下が残っていれば消費する。
    /// </summary>
    /// <returns>押下を消費した場合はtrue</returns>
    internal bool TryConsume() {

        if (_remaining <= 0.0f) {

            return false;

        }

        _remaining = 0.0f;
        return true;

    }
    /// <summary>
    /// 覚えている押下を消す。
    /// </summary>
    internal void Clear() {

        _remaining = 0.0f;

    }

}
