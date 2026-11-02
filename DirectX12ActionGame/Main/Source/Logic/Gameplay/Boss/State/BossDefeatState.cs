namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃破演出の部品が付いていないボスの共通の撃破。攻撃を止めて勝利を確定し、倒れるTimelineを最後まで再生して保持する。
/// </summary>
internal sealed class BossDefeatState : IBossState {

    /// <summary>
    /// 撃破の表示名を取得する。
    /// </summary>
    public string DisplayName => "Defeated";
    /// <summary>
    /// 撃破後は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 撃破後は段階の気を消す。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;
    /// <summary>
    /// 攻撃判定を取り消してHPを0にし、倒れるTimelineを再生する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.Strikes.Clear();
        owner.Health.Set(0);
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.Death));

    }
    /// <summary>
    /// 倒れるTimelineを進める。終わった後は最後の姿勢のまま、再戦で状態を出るまで保持する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) => owner.Timeline.Tick(deltaSeconds);
    /// <summary>
    /// 再生を止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) => owner.Timeline.Stop();

}
