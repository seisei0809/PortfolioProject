using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 床で倒れた姿勢を保ち、反撃の時間を終えて起き上がりへ進む。
/// </summary>
internal sealed class DragonDownLoopStep : DragonDownStep {

    /// <summary>
    /// 倒れている間は接地曲線で床の高さへ揃える。
    /// </summary>
    protected override bool AlignsContact => true;

    /// <summary>
    /// 撃墜一回の所有者・設定・接地先を受け取る。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    internal DragonDownLoopStep(DragonDownContext context) : base(context) {

    }
    /// <summary>
    /// 倒れてもがくClipを繰り返し始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.DownClip, loop: true);

    }
    /// <summary>
    /// 反撃できる時間を待ち、Breakの倍率を解除して起き上がりへ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        if (Elapsed < Owner.Profile.Defense.BreakSeconds) {

            return false;

        }
        Owner.Defense.EndBreak();
        return true;

    }

}
