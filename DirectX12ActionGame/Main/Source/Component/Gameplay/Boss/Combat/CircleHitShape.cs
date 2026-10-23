using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 円形の範囲。中心から半径までを一度に判定する。
/// </summary>
internal sealed class CircleHitShape : HitShape {

    /// <summary>
    /// 円の半径を保持する。
    /// </summary>
    private readonly float _radius;

    /// <summary>
    /// 必要な基本形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Cylinder;
    /// <summary>
    /// 円の半径で初期化する。
    /// </summary>
    /// <param name="radius">円の半径（m）</param>
    internal CircleHitShape(float radius) {

        _radius = radius;

    }
    /// <summary>
    /// 判定範囲を実際の形状へ配置する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">全高</param>
    /// <returns>形状配置</returns>
    internal override ColliderPose GetCollider(in StrikeVolume volume, float height) {

        Vector3 center = volume.Origin + Vector3.UnitY * (height * 0.5f);
        return new(center, new Vector3(_radius * 2.0f, height, _radius * 2.0f), center);

    }
    /// <summary>
    /// 円の範囲に入っているかを調べる。
    /// </summary>
    /// <param name="volume">判定範囲の位置と向き</param>
    /// <param name="offset">判定の中心から対象の足元への水平なベクトル</param>
    /// <param name="radius">対象の体の半径</param>
    /// <returns>範囲に入っている場合はtrue</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) => offset.Length() <= _radius + radius;

}
