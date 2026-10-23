namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾の累積が閾値を超えた時の小さな怯み。Timelineを再生し終えたら待機へ戻る。
/// </summary>
internal sealed class BossHitReactState : IBossState {

    /// <summary>
    /// 怯みの表示名を取得する。
    /// </summary>
    public string DisplayName => "HitReact";
    /// <summary>
    /// 被弾の反応を受けない。怯みの最中はさらに怯まない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 怯みのTimelineを再生し、攻撃判定を取り消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.Strikes.Clear();
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.HitReact));

    }
    /// <summary>
    /// 再生を進め、終わったら待機へ戻る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (owner.Timeline.Tick(deltaSeconds)) {

            owner.NextRecovery = 0.0f;
            owner.ChangeState(owner.IdleState);

        }

    }
    /// <summary>
    /// 再生を止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) => owner.Timeline.Stop();

}
