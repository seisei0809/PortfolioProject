using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛行経路の点の並びから、任意の時刻の位置と向きを求める。位置は前後の点を通る滑らかな曲線（Catmull-Rom）で、
/// 向きは前後の点の間を滑らかに補間する。Cutの点では前の点から補間せずに瞬間移動する。
/// </summary>
internal sealed class CinematicPath {

    /// <summary>
    /// 経路の点を時刻の順に保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicPathKey> _keys;

    /// <summary>
    /// 最後の点の時刻（秒）を取得する。これより後は最後の点に留まる。
    /// </summary>
    internal float EndTime => _keys[^1].Time;

    /// <summary>
    /// 検証済みの点の並びから経路を作る。
    /// </summary>
    /// <param name="keys">時刻の順に並んだ経路の点</param>
    internal CinematicPath(IReadOnlyList<CinematicPathKey> keys) {

        _keys = keys;

    }

    /// <summary>
    /// 指定した時刻の位置と向きを求める。最初の点より前と最後の点より後は、それぞれ端の点に留まる。
    /// </summary>
    /// <param name="time">演出の開始からの秒数</param>
    /// <returns>World位置と、向き（度、Pitch / Yaw / Roll）</returns>
    internal (Vector3 Position, Vector3 Rotation) Evaluate(float time) {

        if (time <= _keys[0].Time) {

            return (ToVector(_keys[0].Position), Rotation(_keys[0]));

        }
        int next = 1;
        while (next < _keys.Count && _keys[next].Time <= time) {

            ++next;

        }
        if (next >= _keys.Count) {

            CinematicPathKey last = _keys[^1];
            return (ToVector(last.Position), Rotation(last));

        }

        // 次の点がCutなら、その時刻までは前の点に留まる（画面外で待ち、切り替えで瞬間移動する）
        CinematicPathKey from = _keys[next - 1];
        CinematicPathKey to = _keys[next];
        if (to.Cut) {

            return (ToVector(from.Position), Rotation(from));

        }
        float span = to.Time - from.Time;
        float t = span > 0.0f ? (time - from.Time) / span : 1.0f;

        // 前後の点は、同じ連続した区間（Cutをまたがない）にある時だけ曲線の形に使う
        Vector3 p1 = ToVector(from.Position);
        Vector3 p2 = ToVector(to.Position);
        Vector3 p0 = next - 2 >= 0 && !from.Cut ? ToVector(_keys[next - 2].Position) : p1 - (p2 - p1);
        Vector3 p3 = next + 1 < _keys.Count && !_keys[next + 1].Cut ? ToVector(_keys[next + 1].Position) : p2 + (p2 - p1);
        Vector3 position = CatmullRom(p0, p1, p2, p3, t);

        // 向きは角度の近い方へ回り、端で速度0になる補間で滑らかにつなぐ
        float eased = GameMath.SmoothStep(t);
        Vector3 rotation = new(
            float.Lerp(from.Pitch, to.Pitch, eased),
            from.Yaw + ShortestDelta(from.Yaw, to.Yaw) * eased,
            float.Lerp(from.Roll, to.Roll, eased));
        return (position, rotation);

    }

    /// <summary>
    /// 点の向きを（Pitch, Yaw, Roll）の並びで返す。
    /// </summary>
    /// <param name="key">経路の点</param>
    /// <returns>向き（度）</returns>
    private static Vector3 Rotation(CinematicPathKey key) => new(key.Pitch, key.Yaw, key.Roll);
    /// <summary>
    /// p1からp2の間を、前後のp0とp3で曲がり具合を決める曲線（Catmull-Rom）で補間する。
    /// </summary>
    /// <param name="p0">p1の前の点</param>
    /// <param name="p1">区間の始めの点</param>
    /// <param name="p2">区間の終わりの点</param>
    /// <param name="p3">p2の後の点</param>
    /// <param name="t">区間の進み（0〜1）</param>
    /// <returns>補間した位置</returns>
    private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) {

        float t2 = t * t;
        float t3 = t2 * t;
        return 0.5f * (2.0f * p1 + (p2 - p0) * t + (2.0f * p0 - 5.0f * p1 + 4.0f * p2 - p3) * t2 + (3.0f * p1 - p0 - 3.0f * p2 + p3) * t3);

    }
    /// <summary>
    /// 3要素の配列をVector3へ変換する。
    /// </summary>
    /// <param name="values">検証済みの3要素</param>
    /// <returns>変換したVector3</returns>
    private static Vector3 ToVector(float[] values) => new(values[0], values[1], values[2]);
    /// <summary>
    /// fromからtoへ回る、-180〜180度の最短の差を返す。
    /// </summary>
    /// <param name="from">始めの角度（度）</param>
    /// <param name="to">終わりの角度（度）</param>
    /// <returns>最短の差（度）</returns>
    private static float ShortestDelta(float from, float to) {

        float delta = (to - from) % 360.0f;
        if (delta > 180.0f) {

            delta -= 360.0f;

        }
        else if (delta < -180.0f) {

            delta += 360.0f;

        }
        return delta;

    }

}
