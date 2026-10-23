using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 立ち上がりの後に見せるClipを開始し、決めの瞬間の寄り・突きの揺れ・笑顔、繰り返しの決めPoseまでを担当する。倒れ込みが終わるまでボスの時間も進める。
/// </summary>
internal sealed class FinishVictoryStep : IFinisherStep {

    /// <summary>
    /// 俳優を保持する。
    /// </summary>
    private readonly BossFinisherActors _actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    private readonly BossFinisherCamera _camera;
    /// <summary>
    /// 勝利の演出の開始からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 決めの瞬間の寄り・突きの揺れ・勝利表示を開始したかを保持する。
    /// </summary>
    private bool _peaceShown;
    /// <summary>
    /// 繰り返しの決めPoseへ移ったかを保持する。
    /// </summary>
    private bool _loopStarted;
    /// <summary>
    /// ボスの倒れ込みが完了したかを保持する。
    /// </summary>
    private bool _fallen;

    /// <summary>
    /// 決めの瞬間を開始し、勝利表示の確定に使えるかを取得する。
    /// </summary>
    internal bool PeaceShown => _peaceShown;
    /// <summary>
    /// 勝利の演出の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishVictoryStep(BossFinisherActors actors, BossFinisherCamera camera) {

        _actors = actors;
        _camera = camera;

    }

    /// <summary>
    /// 立ち上がりの構図からゆっくり寄る構図へ移り、一度だけの見せるClipを開始する。表情は決めの瞬間まで変えない。
    /// </summary>
    public void Enter() {

        _actors.PlayerPose(_actors.Settings.Clips.Reveal, speed: _actors.Settings.Timing.RevealSpeed);
        _camera.MoveTo("reveal", () => _actors.Player.AimPoint);

    }
    /// <summary>
    /// 決めの瞬間に寄りと突きの揺れを始め、見せ終えたら繰り返しの決めPoseへ切り替える。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>常にfalse</returns>
    public bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        BossFinishTiming timing = _actors.Settings.Timing;
        // 倒れ込みは勝利の演出と並行して、既存の時間倍率のまま最後まで進める。
        if (!_fallen) {

            _fallen = _actors.TickBossFall(deltaSeconds);

        }
        TryShowPeace(timing);
        TryStartLoop(timing);
        return false;

    }
    /// <summary>
    /// 保持するPoseは描画Poseを参照しない。
    /// </summary>
    public void Sync() {

    }
    /// <summary>
    /// 解放は演出全体のDisposeが行うため何もしない。
    /// </summary>
    public void Exit() {

    }

    /// <summary>
    /// 決めの瞬間の寄り・突きの揺れ・笑顔を一度だけ始める。
    /// </summary>
    /// <param name="timing">時間設定</param>
    private void TryShowPeace(BossFinishTiming timing) {

        // PeaceAt / RevealSecondsはClip内の時刻なので、再生速度の倍率で割って実時間へ換算してから比べる。
        if (_peaceShown || _elapsed < timing.PeaceAt / timing.RevealSpeed) {

            return;

        }

        // 決めの瞬間は寄りの構図と短い突きの揺れを同時に見せ、勝利表示へ合わせる。笑顔もこの瞬間に切り替える。
        _peaceShown = true;
        _camera.CutTo("peace", () => _actors.Player.AimPoint);
        _camera.Punch(timing.PunchShakeSeconds, timing.PunchShakeAmplitude);
        _actors.Player.SetExpressionOverride(_actors.Settings.VictoryExpression);

    }
    /// <summary>
    /// 見せ終えた後の、同じ決めの構図で呼吸する繰り返しPoseへ一度だけ切り替える。
    /// </summary>
    /// <param name="timing">時間設定</param>
    private void TryStartLoop(BossFinishTiming timing) {

        if (_loopStarted || _elapsed < timing.RevealSeconds / timing.RevealSpeed) {

            return;

        }

        _loopStarted = true;
        _actors.PlayerPose(_actors.Settings.Clips.Victory, loop: true);

    }

}
