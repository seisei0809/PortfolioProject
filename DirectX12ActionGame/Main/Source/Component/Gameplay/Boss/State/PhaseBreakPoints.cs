using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 決めの一撃で使うPlayerの右拳とボスのあごの位置を、描かれている骨から求める。
/// </summary>
internal static class PhaseBreakPoints {

    /// <summary>
    /// 実際に描かれたPlayerの右拳の位置を返す。骨が見つからなければ例外にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>右拳のWorld位置</returns>
    internal static Vector3 RightHand(BossController owner) {

        if (!EffekseerSpawner.TryGetBoneWorldPosition(owner.Player, owner.Profile.Finish.Aerial.RightHandBone, out Vector3 fist)) {

            throw new InvalidOperationException("Phase break requires the configured right-hand bone.");

        }

        return fist;

    }
    /// <summary>
    /// 妖精の束が届くボスのあごの位置を返す。頭の骨から設定の高さだけずらす。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    /// <returns>あごのWorld位置</returns>
    internal static Vector3 Chin(BossController owner, BossPhaseBreakSettings settings) {

        return ClashGeometry.BossHead(owner) + Vector3.UnitY * settings.ChinOffsetY;

    }

}
