namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの倒れ込みを進めながら、共通の勝利Timelineへ演出を渡す。
/// </summary>
internal sealed class FinishVictoryStep : ISequenceStep {

    /// <summary>
    /// ボスの倒れ込みと壁内制約を保持する。
    /// </summary>
    private readonly OrcFinisherActors actors;
    /// <summary>
    /// ステージ共通の勝利演出を保持する。
    /// </summary>
    private PlayerVictorySequence? victory;
    /// <summary>
    /// 倒れ込みを最後まで再生したかを保持する。
    /// </summary>
    private bool fallen;

    /// <summary>
    /// ピースで勝利表示を開始できるかを取得する。
    /// </summary>
    internal bool PeaceShown => victory?.PeaceShown == true;
    /// <summary>
    /// 撃破演出から共通Timelineへの接続先を受け取る。
    /// </summary>
    /// <param name="actors">撃破演出の人物とボス</param>
    internal FinishVictoryStep(OrcFinisherActors actors) => this.actors = actors;
    /// <summary>
    /// 立ち上がり完了後、共通の腕広げとピースを始める。
    /// </summary>
    public void Enter() {

        PlayerVictoryTimeline timeline = PlayerVictoryTimeline.Load(actors.Boss.AssetManager, actors.Settings.VictoryTimeline);
        victory = new PlayerVictorySequence(actors.Player, actors.Boss.CameraRig, timeline);
        victory.Start();

    }
    /// <summary>
    /// 倒れ込みと共通の勝利演出を同時に進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    /// <returns>保持Poseを続けるため常にfalse</returns>
    public bool Tick(float deltaSeconds) {

        if (!fallen) {

            fallen = actors.TickBossFall(deltaSeconds);

        }
        victory?.Tick(deltaSeconds);
        return false;

    }
    /// <summary>
    /// 勝利演出では骨位置への後追い同期を行わない。
    /// </summary>
    public void Sync() {

    }
    /// <summary>
    /// 再戦やScene切替で共通Timelineの所有権を返す。
    /// </summary>
    public void Exit() {

        victory?.Dispose();
        victory = null;

    }

}
