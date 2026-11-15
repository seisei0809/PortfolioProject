using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 首を振る向きは骨2点から取り、届く距離と高さは相手に合わせて撃つ。
/// 扇を描く炎のように、振りはアニメーションのまま、扇が相手のいる距離を通るようにする時に使う。
/// </summary>
internal sealed class BoneReachProjectileAim : ProjectileAim {

    /// <summary>
    /// 方向の始点と終点の骨が、異なる名前で指定されているかを検証する。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="path">設定元のPath</param>
    internal override void Validate(ProjectileTimelineEvent value, string path) {

        BoneProjectileAim.ValidateBones(value, path);

    }

    /// <summary>
    /// 骨2点の水平の向きへ、相手までの水平距離だけ進んだ相手の足元の高さの点を狙い、山なりで届く初速を返す。
    /// </summary>
    /// <param name="shot">撃つボス・設定・撃ち出す位置・扇の角度・相手の速度</param>
    /// <returns>初速（m/秒）</returns>
    internal override Vector3 InitialVelocity(in ProjectileShot shot) {

        ProjectileTimelineEvent value = shot.Value;
        Vector3 direction = BoneProjectileAim.BoneDirection(shot);
        Vector3 flat = GameMath.Flat(direction);
        if (flat.LengthSquared() < 1.0e-6f) {

            return direction * value.Speed;

        }

        // 相手の位置（移動の先読みを含む）までの水平距離を、首の向きの方向へ取る。
        Vector3 target = shot.Owner.Target.Position + shot.TargetVelocity * value.LeadSeconds;
        float reach = GameMath.Flat(target - shot.Origin).Length() + value.AimForward;
        Vector3 aim = shot.Origin + Vector3.Normalize(flat) * reach;
        aim.Y = target.Y;
        return BallisticVelocity(shot.Origin, aim, value.Speed, value.Gravity) ?? direction * value.Speed;

    }

}
