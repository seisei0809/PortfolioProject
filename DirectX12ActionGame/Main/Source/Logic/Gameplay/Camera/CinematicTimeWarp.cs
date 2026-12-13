namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 速さの点の並びから、演出の時刻ごとの時間の速さを求める。点が無ければ常に1を返す。
/// </summary>
internal sealed class CinematicTimeWarp {

    /// <summary>
    /// 時刻の順に並んだ速さの点を保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicSpeedKey> _keys;

    /// <summary>
    /// 検証済みの速さの点から作る。
    /// </summary>
    /// <param name="keys">時刻の順に並んだ速さの点</param>
    internal CinematicTimeWarp(IReadOnlyList<CinematicSpeedKey> keys) {

        _keys = keys;

    }

    /// <summary>
    /// 指定した時刻の時間の速さを返す。最初の点より前と最後の点より後は端の値を保つ。
    /// </summary>
    /// <param name="time">演出の時計の秒数</param>
    /// <returns>時間の速さ</returns>
    internal float Speed(float time) {

        if (_keys.Count == 0) {

            return 1.0f;

        }
        if (time <= _keys[0].Time) {

            return _keys[0].Speed;

        }
        for (int i = 1; i < _keys.Count; ++i) {

            CinematicSpeedKey to = _keys[i];
            if (time <= to.Time) {

                CinematicSpeedKey from = _keys[i - 1];
                if (from.Speed == to.Speed) {

                    return from.Speed;

                }

                float span = to.Time - from.Time;
                float t = span > 0.0f ? (time - from.Time) / span : 1.0f;
                return float.Lerp(from.Speed, to.Speed, t);

            }

        }
        return _keys[^1].Speed;

    }

}
