namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 区切りの段階を同じActorへ接続し、死亡時に継続できるかを段階自身が返す。
/// </summary>
internal abstract class OrcPhaseBreakStep : SequenceStep {

    /// <summary>
    /// 同じ実行列で共有するActorと設定の接続先。
    /// </summary>
    protected OrcPhaseBreakContext Context { get; }
    /// <summary>
    /// この段階を更新するオーク。
    /// </summary>
    protected OrcBossController Owner => Context.Owner;
    /// <summary>
    /// 演出の設定を取得する。
    /// </summary>
    protected OrcPhaseBreakSettings Settings => Context.Settings;
    /// <summary>
    /// Player死亡時は命中前の演出を中断する。
    /// </summary>
    internal virtual bool ContinuesAfterPlayerDeath => false;

    /// <summary>
    /// 段階を同じ演出の所有者へ接続する。
    /// </summary>
    /// <param name="context">Actorと設定の接続先</param>
    protected OrcPhaseBreakStep(OrcPhaseBreakContext context) => Context = context;

}
