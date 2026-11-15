using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 段階の時計と共通Timelineを同じ順序で進める、中央隕石攻撃の段階の基底。
/// </summary>
internal abstract class DragonCalderaStep : SequenceStep {

    /// <summary>
    /// 攻撃中に共有する所有者・設定・場を取得する。
    /// </summary>
    protected DragonCalderaContext Context { get; }
    /// <summary>
    /// Clipと論理位置を更新するドラゴンを取得する。
    /// </summary>
    protected DragonBossController Owner => Context.Owner;
    /// <summary>
    /// この攻撃の時間・効果の設定を取得する。
    /// </summary>
    protected DragonCalderaSettings Motion => Context.Motion;
    /// <summary>
    /// 周回と離着陸の設定を取得する。
    /// </summary>
    protected DragonFlightSettings Flight => Context.Flight;
    /// <summary>
    /// 位置を拘束された間に、この段階の時計とTimelineを止めるかを取得する。
    /// </summary>
    internal virtual bool PausesWhenHeld => true;

    /// <summary>
    /// 隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・場</param>
    protected DragonCalderaStep(DragonCalderaContext context) => Context = context;
    /// <summary>
    /// 拘束で止めていた進行を再開する。移動する段階は、今の位置から残りを進むよう経路を合わせる。
    /// </summary>
    internal virtual void ResumeAfterHold() {

    }
    /// <summary>
    /// Clipの引き渡し、段階の時計、共通Timeline、固有の動作の順に進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public sealed override bool Tick(float deltaSeconds) {

        BeforeAdvance();
        Elapsed += deltaSeconds;
        Owner.Timeline.Tick(deltaSeconds);
        return Advance(deltaSeconds);

    }

    /// <summary>
    /// Timelineの合図を処理する前に、段階の最初の表示を引き渡す。
    /// </summary>
    protected virtual void BeforeAdvance() {

    }
    /// <summary>
    /// 更新済みの時計とTimelineを使って、この段階の動作を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    protected abstract bool Advance(float deltaSeconds);

}
