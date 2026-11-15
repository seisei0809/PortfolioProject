using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出に入る時に、空中にいるプレイヤーを足場の上へ下ろす。
/// 回廊の隙間や外周の外で跳んでいる時に演出が始まると、操作できないまま落ちるため、演出の最初のFrame（カメラが切り替わる時）に移す。
/// 足元の真上からのRayと、足元を囲む円周上の8本のRayを半径を広げながら試し、縁から離れた最寄りの床へ下ろす（GroundLandingSearch）。
/// </summary>
internal static class DragonCinematicFooting {

    /// <summary>
    /// Rayを下ろし始める、足元かステージの中央の高い方からさらに上の距離（m）。回廊の上面より高くする。
    /// </summary>
    private const float ProbeHeight = 6.0f;
    /// <summary>
    /// Rayを下ろし始める高さから下へ探す距離（m）。下の雲海まで落ち始めていても上の床を見つけられる長さにする。
    /// </summary>
    private const float ProbeDepth = 40.0f;
    /// <summary>
    /// 円の半径を広げる間隔（m）。
    /// </summary>
    private const float RadiusStep = 1.0f;
    /// <summary>
    /// 探す円の半径の上限（m）。外周の外の上空からでも外の回廊へ届く長さにする。
    /// </summary>
    private const float MaximumRadius = 60.0f;
    /// <summary>
    /// 足場の縁にかからないよう、周りに床が続いていることを確かめる距離（m）。
    /// </summary>
    private const float EdgeMargin = 1.0f;
    /// <summary>
    /// 縁の確認で同じ床とみなす高さの差（m）。
    /// </summary>
    private const float HeightTolerance = 0.25f;

    /// <summary>
    /// プレイヤーが接地していなければ、真下か周りの最寄りの床の上へ移す。
    /// </summary>
    /// <param name="owner">プレイヤーを参照するボス</param>
    /// <param name="center">ステージの中央（World）</param>
    internal static void Settle(BossController owner, Vector3 center) {

        PlayerController player = owner.Player;
        if (player.Motor.IsGrounded) {

            return;

        }

        // Positionは足元。Teleportは足元からFootOffset上のTransformの位置を受け取る。
        Vector3 feet = player.Position;
        GroundLandingSettings search = new(MathF.Max(feet.Y, center.Y) + ProbeHeight, ProbeDepth, RadiusStep, MaximumRadius,
            EdgeMargin, HeightTolerance);
        if (GroundLandingSearch.Find(player.Motor.ProbeGroundHeightAt, feet, search) is Vector3 landing) {

            player.Motor.Teleport(landing + Vector3.UnitY * player.FootOffset);

        }

    }

}
