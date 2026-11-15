using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 両端を追従する表示を間隔ごとに流し、到達時に消す。表示の生成と移動は呼出側が提供する。
/// </summary>
/// <typeparam name="T">表示1つの型</typeparam>
internal sealed class DragonBeamStream<T> : IDisposable where T : class {

    /// <summary>
    /// 表示を作る関数を保持する。
    /// </summary>
    private readonly Func<Vector3, T?> _spawn;
    /// <summary>
    /// 表示を動かす関数を保持する。
    /// </summary>
    private readonly Action<T, Vector3> _move;
    /// <summary>
    /// 表示を消す関数を保持する。
    /// </summary>
    private readonly Action<T> _stop;
    /// <summary>
    /// 1つ流すごとの間隔（秒）を保持する。
    /// </summary>
    private readonly float _interval;
    /// <summary>
    /// 流れる速さ（m/秒）を保持する。
    /// </summary>
    private readonly float _speed;
    /// <summary>
    /// 流れている表示と、始点からの距離を保持する。
    /// </summary>
    private readonly List<(T Item, float Distance)> _items = [];
    /// <summary>
    /// 次の表示を流すまでの残り秒数を保持する。
    /// </summary>
    private float _untilNext;

    /// <summary>
    /// 流れている表示の数を取得する。
    /// </summary>
    internal int Count => _items.Count;

    /// <summary>
    /// 表示の作り方・動かし方・消し方と、流す間隔と速さを受け取る。
    /// </summary>
    /// <param name="spawn">表示を作る関数</param>
    /// <param name="move">表示を動かす関数</param>
    /// <param name="stop">表示を消す関数</param>
    /// <param name="interval">1つ流すごとの間隔（秒）</param>
    /// <param name="speed">流れる速さ（m/秒）</param>
    internal DragonBeamStream(Func<Vector3, T?> spawn, Action<T, Vector3> move, Action<T> stop, float interval, float speed) {

        _spawn = spawn;
        _move = move;
        _stop = stop;
        _interval = interval;
        _speed = speed;

    }
    /// <summary>
    /// 流れている表示をすべて消す。
    /// </summary>
    public void Dispose() {

        foreach ((T item, _) in _items) {

            _stop(item);

        }

        _items.Clear();

    }
    /// <summary>
    /// 新しい表示を流し、流れている表示を進めて、終点に届いたものを消す。
    /// </summary>
    /// <param name="from">始点</param>
    /// <param name="to">終点</param>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    internal void Tick(Vector3 from, Vector3 to, float deltaSeconds) {

        float length = Vector3.Distance(from, to);
        _untilNext -= deltaSeconds;
        while (_untilNext <= 0.0f) {

            _untilNext += _interval;
            if (_spawn(from) is T item) {

                _items.Add((item, 0.0f));

            }

        }

        for (int index = _items.Count - 1; index >= 0; --index) {

            (T item, float distance) = _items[index];
            distance += _speed * deltaSeconds;
            if (distance >= length) {

                _stop(item);
                _items.RemoveAt(index);
                continue;

            }

            _items[index] = (item, distance);
            _move(item, length > 1.0e-4f ? Vector3.Lerp(from, to, distance / length) : to);

        }

    }

}
