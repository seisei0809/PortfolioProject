using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 突進の各段階が共有する所有者と設定。時計と固有の表示は各段階へ分ける。
/// </summary>
internal abstract class DragonChargeStep : SequenceStep {

    /// <summary>
    /// 攻撃の終了まで共有する、所有者・設定・固定した進路を取得する。
    /// </summary>
    protected DragonChargeContext Context { get; }
    /// <summary>
    /// 接地と移動を更新するドラゴンを取得する。
    /// </summary>
    protected DragonBossController Owner => Context.Owner;
    /// <summary>
    /// 突進の時間・速度・Clip・判定の設定を取得する。
    /// </summary>
    protected DragonChargeSettings Motion => Context.Motion;
    /// <summary>
    /// 通常移動と同じ床の接続を取得する。
    /// </summary>
    protected DragonFooting Footing => Owner.Footing;
    /// <summary>
    /// この段階の間は被弾で攻撃を中断しないかを取得する。
    /// </summary>
    internal virtual bool IsUninterruptible => false;

    /// <summary>
    /// 段階が使う突進一回分の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・固定進路</param>
    protected DragonChargeStep(DragonChargeContext context) => Context = context;

}
