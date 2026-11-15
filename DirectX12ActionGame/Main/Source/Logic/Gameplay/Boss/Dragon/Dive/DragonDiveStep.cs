using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 急降下の各段階へ、所有者と読み込み済みの設定・着地点を渡す。
/// </summary>
internal abstract class DragonDiveStep : SequenceStep {

    /// <summary>
    /// 攻撃の終了まで共有する所有者・設定・着地点を取得する。
    /// </summary>
    protected DragonDiveContext Context { get; }
    /// <summary>
    /// 移動と命中を照合するドラゴンを取得する。
    /// </summary>
    protected DragonBossController Owner => Context.Owner;
    /// <summary>
    /// 急降下の時間・Clip・判定の設定を取得する。
    /// </summary>
    protected DragonDiveSettings Motion => Context.Motion;
    /// <summary>
    /// 通常移動と共有する床の窓口を取得する。
    /// </summary>
    protected DragonFooting Footing => Owner.Footing;
    /// <summary>
    /// この段階の間は被弾で攻撃を中断しないかを取得する。
    /// </summary>
    internal virtual bool IsUninterruptible => false;
    /// <summary>
    /// 位置を拘束された間に、この段階の進行を止めるかを取得する。止めないと、着く前に着弾や着地へ進む。
    /// </summary>
    internal virtual bool PausesWhenHeld => true;

    /// <summary>
    /// 急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・着地点</param>
    protected DragonDiveStep(DragonDiveContext context) => Context = context;
    /// <summary>
    /// 拘束で止めていた進行を再開する。移動する段階は、今の位置から残りを進むよう経路を合わせる。
    /// </summary>
    internal virtual void ResumeAfterHold() {

    }

}
