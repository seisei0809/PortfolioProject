using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中で撃たれた瞬間の反応を見せてから落下へ進む。
/// </summary>
internal sealed class DragonDownHitStep : DragonDownStep {

    /// <summary>
    /// 空中で撃たれた反応は、拘束が解けた現在地から落下へ移る。
    /// </summary>
    internal override bool FallsAfterHold => true;

    /// <summary>
    /// 撃墜一回の所有者・設定・接地先を受け取る。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    internal DragonDownHitStep(DragonDownContext context) : base(context) {

    }
    /// <summary>
    /// 空中で撃たれた反応のClipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.HitClip, loop: false);

    }
    /// <summary>
    /// 空中の被弾反応を終えて、現在地からの落下へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        return Elapsed >= Motion.HitSeconds;

    }

}
