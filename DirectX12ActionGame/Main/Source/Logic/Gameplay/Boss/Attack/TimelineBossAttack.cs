namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timeline JSONだけで表せる攻撃。予兆・踏み込み・判定・演出はすべてTimelineの時間窓とイベントに書き、このクラスは再生するだけ。
/// 薙ぎ払い・振り下ろし・2連・回転斬り・踏みつけ・地割れがこの実装を使う。
/// </summary>
internal sealed class TimelineBossAttack : BossAttack {

    /// <summary>
    /// 攻撃のTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _timeline;

    /// <summary>
    /// 攻撃のTimelineを読み込む。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    internal TimelineBossAttack(BossController owner, BossAttackSettings settings) : base(owner, settings) {

        _timeline = ActionTimeline.Load(owner.AssetManager, settings.Timeline);

    }
    /// <summary>
    /// Timelineを先頭から再生する。
    /// </summary>
    internal override void Enter() => Owner.Timeline.Start(_timeline, Owner.Phase.SpeedScale * Settings.TimelineSpeedScale,
        Owner.Phase.AttackTailSeconds);
    /// <summary>
    /// Timelineを進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <returns>Timelineが終わった場合はtrue</returns>
    internal override bool Tick(float deltaSeconds) => Owner.Timeline.Tick(deltaSeconds);
    /// <summary>
    /// 再生を止める。
    /// </summary>
    internal override void Exit() => Owner.Timeline.Stop();

}
