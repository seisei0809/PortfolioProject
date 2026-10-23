using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 中心から外へ広がる輪の範囲。輪の太さの帯だけが当たり、内側と外側は当たらない。
/// </summary>
internal sealed class RingHitShape : HitShape {

    /// <summary>
    /// 広がり始めの半径を保持する。
    /// </summary>
    private readonly float _startRadius;
    /// <summary>
    /// 広がり切った時の半径を保持する。
    /// </summary>
    private readonly float _endRadius;
    /// <summary>
    /// 輪の太さを保持する。
    /// </summary>
    private readonly float _thickness;

    /// <summary>
    /// 必要な基本形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Cylinder;
    /// <summary>
    /// 輪の広がり方と太さで初期化する。
    /// </summary>
    /// <param name="startRadius">広がり始めの半径（m）</param>
    /// <param name="endRadius">広がり切った時の半径（m）</param>
    /// <param name="thickness">輪の太さ（m）</param>
    internal RingHitShape(float startRadius, float endRadius, float thickness) {

        _startRadius = startRadius;
        _endRadius = endRadius;
        _thickness = thickness;

    }
    /// <summary>
    /// 判定範囲を実際の形状へ配置する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">全高</param>
    /// <returns>形状配置</returns>
    internal override ColliderPose GetCollider(in StrikeVolume volume, float height) {

        float outer = _startRadius + (_endRadius - _startRadius) * volume.Progress + _thickness * 0.5f;
        Vector3 center = volume.Origin + Vector3.UnitY * (height * 0.5f);
        return new(center, new Vector3(outer * 2.0f, height, outer * 2.0f), center);

    }
    /// <summary>
    /// 輪の内側へ完全に入った相手だけ除外する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="offset">相手までの水平差</param>
    /// <param name="radius">相手の半径</param>
    /// <returns>追加条件を満たすか</returns>
    internal override bool Accepts(in StrikeVolume volume, Vector3 offset, float radius) {

        return offset.Length() + radius >= _startRadius + (_endRadius - _startRadius) * volume.Progress - _thickness * 0.5f;

    }
    /// <summary>
    /// 輪の帯に入っているかを調べる。帯の位置は進行度に合わせて外へ広がる。
    /// </summary>
    /// <param name="volume">判定範囲の位置と向き</param>
    /// <param name="offset">判定の中心から対象の足元への水平なベクトル</param>
    /// <param name="radius">対象の体の半径</param>
    /// <returns>範囲に入っている場合はtrue</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) {

        float ring = _startRadius + (_endRadius - _startRadius) * volume.Progress;
        return MathF.Abs(offset.Length() - ring) <= _thickness * 0.5f + radius;

    }

}
