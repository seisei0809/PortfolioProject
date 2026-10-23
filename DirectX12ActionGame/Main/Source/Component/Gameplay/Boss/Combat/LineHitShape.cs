using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 正面へ伸びる直線（帯）の範囲。
/// </summary>
internal sealed class LineHitShape : HitShape {

    /// <summary>
    /// 正面へ伸びる長さを保持する。
    /// </summary>
    private readonly float _length;
    /// <summary>
    /// 帯の幅を保持する。
    /// </summary>
    private readonly float _width;
    /// <summary>
    /// 長さを持続の進行度に合わせて伸ばすかを保持する。
    /// </summary>
    private readonly bool _grow;

    /// <summary>
    /// 必要な基本形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Box;
    /// <summary>
    /// 帯の長さと幅で初期化する。
    /// </summary>
    /// <param name="length">正面へ伸びる長さ（m）</param>
    /// <param name="width">帯の幅（m）</param>
    /// <param name="grow">長さを持続の進行度に合わせて伸ばすか</param>
    internal LineHitShape(float length, float width, bool grow) {

        _length = length;
        _width = width;
        _grow = grow;

    }
    /// <summary>
    /// 判定範囲を実際の形状へ配置する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">全高</param>
    /// <returns>形状配置</returns>
    internal override ColliderPose GetCollider(in StrikeVolume volume, float height) {

        float length = Math.Max(0.001f, _grow ? _length * volume.Progress : _length);
        Vector3 center = volume.Origin + volume.Forward * (length * 0.5f) + Vector3.UnitY * (height * 0.5f);
        return new(center, new Vector3(_width, height, length), center);

    }
    /// <summary>
    /// 帯の範囲に入っているかを調べる。伸びる帯では、進行度までに通った長さだけが当たる。
    /// </summary>
    /// <param name="volume">判定範囲の位置と向き</param>
    /// <param name="offset">判定の中心から対象の足元への水平なベクトル</param>
    /// <param name="radius">対象の体の半径</param>
    /// <returns>範囲に入っている場合はtrue</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) {

        float along = Vector3.Dot(offset, volume.Forward);
        float side = Vector3.Dot(offset, volume.Right);
        float length = _grow ? _length * volume.Progress : _length;
        return along >= -radius && along <= length + radius && MathF.Abs(side) <= _width * 0.5f + radius;

    }

}
