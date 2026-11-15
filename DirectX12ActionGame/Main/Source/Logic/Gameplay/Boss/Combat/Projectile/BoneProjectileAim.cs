using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 今の姿勢の骨2点を結ぶ方向へ撃つ。首を振りながら吐く炎のように、アニメーションの向きへ合わせる時に使う。
/// </summary>
internal sealed class BoneProjectileAim : ProjectileAim {

    /// <summary>
    /// 方向の始点と終点の骨が、異なる名前で指定されているかを検証する。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="path">設定元のPath</param>
    internal override void Validate(ProjectileTimelineEvent value, string path) {

        ValidateBones(value, path);

    }
    /// <summary>
    /// 骨2点のWorld位置から方向を求め、その向きの初速を返す。
    /// </summary>
    /// <param name="shot">撃つボス・設定・撃ち出す位置・扇の角度・相手の速度</param>
    /// <returns>初速（m/秒）</returns>
    internal override Vector3 InitialVelocity(in ProjectileShot shot) {

        return BoneDirection(shot) * shot.Value.Speed;

    }

    /// <summary>
    /// 方向の始点と終点の骨が、異なる名前で指定されているかを検証する。骨の向きを使う他の狙い方とも共有する。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void ValidateBones(ProjectileTimelineEvent value, string path) {

        SettingsValidation.Text(value.DirectionFromBone, path + ".directionFromBone");
        SettingsValidation.Text(value.DirectionToBone, path + ".directionToBone");
        SettingsValidation.Require(value.DirectionFromBone != value.DirectionToBone, path + ".directionToBone", "方向の始点とは異なる骨を指定してください。");

    }

    /// <summary>
    /// 今の姿勢の骨2点のWorld位置から、始点から終点への向きを返す。
    /// </summary>
    /// <param name="shot">撃つボスと設定</param>
    /// <returns>長さ1の向き</returns>
    internal static Vector3 BoneDirection(in ProjectileShot shot) {

        ProjectileTimelineEvent value = shot.Value;
        if (!EffekseerSpawner.TryGetBoneWorldPosition(shot.Owner, value.DirectionFromBone, out Vector3 from)
            || !EffekseerSpawner.TryGetBoneWorldPosition(shot.Owner, value.DirectionToBone, out Vector3 to)
            || Vector3.DistanceSquared(from, to) < 1.0e-6f) {

            throw new InvalidOperationException($"飛び道具の向きを求められません: {value.DirectionFromBone} → {value.DirectionToBone}");

        }
        return Vector3.Normalize(to - from);

    }

}
