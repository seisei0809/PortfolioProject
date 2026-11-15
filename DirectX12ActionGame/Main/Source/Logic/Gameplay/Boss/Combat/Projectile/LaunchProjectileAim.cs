using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの向きから見た決まった方向へ撃つ。扇の角度で左右へ振り分ける。
/// </summary>
internal sealed class LaunchProjectileAim : ProjectileAim {

    /// <summary>
    /// 指定方向をボスの向きへ合わせ、扇の角度だけ回した初速を求める。
    /// </summary>
    /// <param name="shot">撃つボス・設定・撃ち出す位置・扇の角度・相手の速度</param>
    /// <returns>初速（m/秒）</returns>
    internal override Vector3 InitialVelocity(in ProjectileShot shot) {

        Vector3 forward = shot.Owner.Forward;
        IReadOnlyList<float> direction = shot.Value.LaunchDirection;
        Vector3 local = GameMath.RightOf(forward) * direction[0] + Vector3.UnitY * direction[1] + forward * direction[2];
        return Vector3.Normalize(Vector3.Transform(local, shot.Turn)) * shot.Value.Speed;

    }

}
