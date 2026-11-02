using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 膝つき完了時の顎の前後位置を基準に、ボス正面の踏み切り位置を固定する。構えの間にPlayerを滑らせ、跳躍と着地の足元も配置する。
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
    /// 膝つき完了時に確定した、ボスの足元から正面の踏み切り位置までの距離を保持する。
    /// </summary>
    private float _forwardDistance;

    /// <summary>
    /// 滑り終わりのPlayerの足元の位置を取得する。踏み切りの跳躍もこの上で行う。
    /// </summary>
    internal Vector3 Goal => _goal;

    /// <summary>
    /// 膝つき完了時の顎をボスの正面軸へ投影し、踏み切り位置の相対距離を固定する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="chin">膝つき完了時のボスのあごの位置</param>
    /// <param name="chinOffset">顎の投影位置からボスの正面側へずらす距離（m）</param>
    internal void Capture(OrcBossController owner, Vector3 chin, float chinOffset) {

        Vector3 forward = GameMath.FlatDirection(owner.Forward, 1.0e-4f, Vector3.UnitZ);
        _forwardDistance = Vector3.Dot(GameMath.Flat(chin - owner.Position), forward) + chinOffset;

    }
    /// <summary>
    /// 攻撃入力時のPlayer位置から、固定したボス正面の到着点への移動を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Begin(OrcBossController owner) {

        _start = owner.Target.Position;
        // 待機中の顎の揺れとPlayerの回り込みは到着点へ反映せず、ボスの足元の高さで正面へ置く。
        Vector3 forward = GameMath.FlatDirection(owner.Forward, 1.0e-4f, Vector3.UnitZ);
        _goal = ClashGeometry.ClampToArena(owner, owner.Position + forward * _forwardDistance);

    }
    /// <summary>
    /// 進み具合に応じてPlayerを滑らせ、ボスの方を向かせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="progress">滑りの進み具合（0から1）</param>
    internal void Move(OrcBossController owner, float progress) {

        float t = Math.Clamp(progress, 0.0f, 1.0f);
        float eased = GameMath.SmoothStep(t);
        Place(owner, Vector3.Lerp(_start, _goal, eased));

    }
    /// <summary>
    /// Playerの足元を指定の位置へ置き、ボスの方を向かせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="foot">Playerの足元の位置</param>
    internal void Place(OrcBossController owner, Vector3 foot) {

        owner.Target.Motor.Teleport(foot + Vector3.UnitY * owner.Target.FootOffset);
        owner.Target.Motor.FaceImmediately(GameMath.FlatDirection(owner.Position - foot, 1.0e-4f, Vector3.UnitZ));

    }

}
