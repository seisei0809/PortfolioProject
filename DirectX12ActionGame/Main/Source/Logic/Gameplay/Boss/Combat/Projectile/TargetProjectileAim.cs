using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 相手の足元（移動の先読みを含む）を狙う。重力があれば同じ点へ届く山なりにする。
/// </summary>
internal sealed class TargetProjectileAim : ProjectileAim {

    /// <summary>
    /// 扇の角度だけ狙う点をボスの周りに回し、その点へ届く初速を求める。
    /// </summary>
    /// <param name="shot">撃つボス・設定・撃ち出す位置・扇の角度・相手の速度</param>
    /// <returns>初速（m/秒）</returns>
    internal override Vector3 InitialVelocity(in ProjectileShot shot) {

        BossController owner = shot.Owner;
        ProjectileTimelineEvent value = shot.Value;
        Vector3 aim = owner.Target.Position + shot.TargetVelocity * value.LeadSeconds;
        Vector3 toAim = GameMath.Flat(aim - owner.Position);
        Vector3 flatForward = toAim.LengthSquared() > 1.0e-4f ? Vector3.Normalize(toAim) : owner.Forward;
        aim += flatForward * value.AimForward;
        // 扇の角度は、ボスの足元を中心に狙う点を水平に回して作る。高さは相手の足元のまま。
        Vector3 pivot = new(owner.Position.X, aim.Y, owner.Position.Z);
        aim = pivot + Vector3.Transform(aim - pivot, shot.Turn);
        return BallisticVelocity(shot.Origin, aim, value.Speed, value.Gravity) ?? owner.Forward * value.Speed;

    }

}
