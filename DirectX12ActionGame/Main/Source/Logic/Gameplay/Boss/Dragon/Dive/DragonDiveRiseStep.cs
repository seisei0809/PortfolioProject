using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 現在地から真上へ上がり、急降下の構えへつなぐ。
/// </summary>
internal sealed class DragonDiveRiseStep : DragonDiveStep {

    /// <summary>
    /// 真上へ上がる始点と構えの位置。開始時の位置から決め、拘束で動かされた後はその位置から続ける。
    /// </summary>
    private ResumableSegment _rise;

    /// <summary>
    /// 真上へ上がる段階を急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">急降下一回の所有者・設定・着地点</param>
    internal DragonDiveRiseStep(DragonDiveContext context) : base(context) {

    }
    /// <summary>
    /// 現在地から真上の構えの位置を決め、上昇のClipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _rise.Begin(Owner.Position, Owner.Position + Vector3.UnitY * Motion.RiseHeight);
        Context.Play(Motion.RiseClip, loop: true);

    }
    /// <summary>
    /// 相手へ向き直りながら上昇し、構えの高さへ着いたら止まる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    /// <summary>
    /// 拘束で動かされた今の位置から、残りの時間で構えの高さへ上がる。
    /// </summary>
    internal override void ResumeAfterHold() =>
        _rise.ResumeFrom(Owner.Position, GameMath.SmoothStep(Math.Clamp(Elapsed / Motion.RiseSeconds, 0.0f, 1.0f)));
    /// <summary>
    /// 相手へ向き直りながら上昇し、構えの高さへ着いたら止まる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        Owner.FaceTarget(Motion.TurnSpeed * deltaSeconds);
        float t = Math.Clamp(Elapsed / Motion.RiseSeconds, 0.0f, 1.0f);
        Owner.Motor.Teleport(_rise.At(GameMath.SmoothStep(t)) + Vector3.UnitY * Owner.FootOffset);
        return t >= 1.0f;

    }

}
