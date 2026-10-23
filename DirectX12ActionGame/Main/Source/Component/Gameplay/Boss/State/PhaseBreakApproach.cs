using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 決めの一撃の構えの間に、Playerをボスのあごの真下へ滑らせて向きを合わせる。踏み切りから着地までは到着点の上で跳ばせるため、足元の配置も担当する。
/// 操作は止めたまま、Playerの位置と向きだけを動かす。
/// </summary>
internal sealed class PhaseBreakApproach {

    /// <summary>
    /// 滑り始めた時のPlayerの足元の位置を保持する。
    /// </summary>
    private Vector3 _start;
    /// <summary>
    /// 滑り終わりのPlayerの足元の位置を保持する。
    /// </summary>
    private Vector3 _goal;

    /// <summary>
    /// 滑り終わりのPlayerの足元の位置を取得する。踏み切りの跳躍もこの上で行う。
    /// </summary>
    internal Vector3 Goal => _goal;

    /// <summary>
    /// 滑り始めの位置と、攻撃入力時点のあごの真下から、Player側へ指定の距離ずらした壁の内側の終点を決める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="chin">攻撃入力時点のボスのあごの位置</param>
    /// <param name="chinOffset">あごの真下からPlayer側へずらす距離（m）</param>
    internal void Begin(BossController owner, Vector3 chin, float chinOffset) {

        _start = owner.Target.Position;
        // あごを地面へ投影した点を基準にし、Playerの現在の側へ少しずらす。
        Vector3 chinOnGround = new(chin.X, _start.Y, chin.Z);
        Vector3 toPlayer = GameMath.FlatDirection(_start - chinOnGround, 1.0e-4f, GameMath.FlatDirection(owner.Forward, 1.0e-4f, Vector3.UnitZ));
        _goal = ClashGeometry.ClampToArena(owner, chinOnGround + toPlayer * chinOffset);

    }
    /// <summary>
    /// 進み具合に応じてPlayerを滑らせ、ボスの方を向かせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="progress">滑りの進み具合（0から1）</param>
    internal void Move(BossController owner, float progress) {

        float t = Math.Clamp(progress, 0.0f, 1.0f);
        float eased = t * t * (3.0f - 2.0f * t);
        Place(owner, Vector3.Lerp(_start, _goal, eased));

    }
    /// <summary>
    /// Playerの足元を指定の位置へ置き、ボスの方を向かせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="foot">Playerの足元の位置</param>
    internal void Place(BossController owner, Vector3 foot) {

        owner.Target.Motor.Teleport(foot + Vector3.UnitY * owner.Target.FootOffset);
        owner.Target.Motor.FaceImmediately(GameMath.FlatDirection(owner.Position - foot, 1.0e-4f, Vector3.UnitZ));

    }

}
