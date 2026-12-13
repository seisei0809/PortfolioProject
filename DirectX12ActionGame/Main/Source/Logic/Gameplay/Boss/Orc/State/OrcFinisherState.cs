namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最終成功の連続演出を所有し、決めの瞬間に勝利を確定して再戦まで保持する。
/// </summary>
internal sealed class OrcFinisherState : IOrcBossState {

    /// <summary>
    /// 現在所有するフィニッシュの進行を保持する。
    /// </summary>
    private OrcFinisherSequence? _sequence;

    /// <summary>
    /// 撃破の表示名を取得する。
    /// </summary>
    public string DisplayName => "Defeated";
    /// <summary>
    /// 撃破の最中は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 撃破の最中はオーラを出さない。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;
    /// <summary>
    /// 通常の死亡爆発や周回カメラを重ねず、専用の進行へ接続する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(OrcBossController owner) {

        _sequence?.Dispose();
        _sequence = new OrcFinisherSequence(owner);

    }
    /// <summary>
    /// 最終入力を含む演出を進め、決めの瞬間にだけHPを0へする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">通常戦闘の時間。演出は実時間を使う</param>
    public void Tick(OrcBossController owner, float deltaSeconds) {

        // 最後の入力待ちと勝利の構えの間を除き、演出を飛ばせる。
        if (_sequence?.Skippable == true) {

            owner.CinematicSkip.Offer();

        }
        _sequence?.Tick(owner.RealDelta);
        if (_sequence?.Aborted == true) {

            owner.ChangeState(owner.IdleState);
            return;

        }
        // 決めの瞬間を見せた時点で勝利を確定し、演出自体は再戦で状態を出るまで保持する。
        if (_sequence?.PeaceShown == true && owner.IsAlive) {

            owner.Health.Set(0);

        }

    }
    /// <summary>
    /// 描画Poseに追従する処理を実行する。
    /// </summary>
    public void LateSync(OrcBossController owner) => _sequence?.Sync();
    /// <summary>
    /// 再戦・中断・無効化でも、所有する状態を返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(OrcBossController owner) {

        _sequence?.Dispose();
        _sequence = null;

    }

}
