using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 扇形の範囲。正面を中心に角度の幅だけ開き、半径まで届く。
/// </summary>
internal sealed class FanHitShape : HitShape {

    /// <summary>
    /// 扇の半径を保持する。
    /// </summary>
    private readonly float _radius;
    /// <summary>
    /// 扇の半分の開き角（ラジアン）を保持する。
    /// </summary>
    private readonly float _halfAngle;

    /// <summary>
    /// 必要な基本形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Cylinder;
    /// <summary>
    /// 扇の半径と開き角で初期化する。
    /// </summary>
    /// <param name="radius">扇の半径（m）</param>
    /// <param name="angleDegrees">扇の全体の開き角（度）</param>
    internal FanHitShape(float radius, float angleDegrees) {

        _radius = radius;
        _halfAngle = GameMath.DegreesToRadians(angleDegrees * 0.5f);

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
    /// 接触を正面の角度内に絞る。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="offset">相手までの水平差</param>
    /// <param name="radius">相手の半径</param>
    /// <returns>追加条件を満たすか</returns>
    internal override bool Accepts(in StrikeVolume volume, Vector3 offset, float radius) {

        float distance = offset.Length();
        return distance <= radius || MathF.Acos(Math.Clamp(Vector3.Dot(volume.Forward, offset / distance), -1.0f,
            1.0f)) <= _halfAngle + MathF.Asin(Math.Min(radius / distance, 1.0f));

    }
    /// <summary>
    /// 扇の範囲に入っているかを調べる。対象の体の大きさぶん、角度にも余裕を持たせる。
    /// </summary>
    /// <param name="volume">判定範囲の位置と向き</param>
    /// <param name="offset">判定の中心から対象の足元への水平なベクトル</param>
    /// <param name="radius">対象の体の半径</param>
    /// <returns>範囲に入っている場合はtrue</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) {

        float distance = offset.Length();
        if (distance > _radius + radius) {

            return false;

        }

        if (distance <= radius) {

            return true;

        }

        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(volume.Forward, offset / distance), -1.0f, 1.0f));
        float margin = MathF.Asin(Math.Min(radius / distance, 1.0f));
        return angle <= _halfAngle + margin;

    }

}
