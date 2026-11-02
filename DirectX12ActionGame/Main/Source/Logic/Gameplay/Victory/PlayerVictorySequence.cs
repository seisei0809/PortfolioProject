using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通の勝利Timelineを進め、ピースの瞬間と保持Poseを呼び出し元へ伝える。
/// </summary>
internal sealed class PlayerVictorySequence : IDisposable {

    /// <summary>
    /// Poseと表情を再生する人物を保持する。
    /// </summary>
    private readonly PlayerController player;
    /// <summary>
    /// 演出のカメラを受け取るRigを保持する。
    /// </summary>
    private readonly PlayerCameraRig? rig;
    /// <summary>
    /// 共通のClip・時刻・構図を保持する。
    /// </summary>
    private readonly PlayerVictoryTimeline timeline;
    /// <summary>
    /// 人物だけを基準にしたカメラを保持する。
    /// </summary>
    private readonly PlayerVictoryCamera camera;
    /// <summary>
    /// 開始前の操作・無敵・重力停止を保持する。
    /// </summary>
    private readonly (bool Locked, bool Invulnerable, bool Gravity) previous;
    /// <summary>
    /// 腕を広げるClipを開始したかを保持する。
    /// </summary>
    private bool revealing;
    /// <summary>
    /// 繰り返しPoseを開始したかを保持する。
    /// </summary>
    private bool looping;
    /// <summary>
    /// 二重解放を防ぐ状態を保持する。
    /// </summary>
    private bool disposed;
    /// <summary>
    /// 腕を広げるClipの開始後の実秒数を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// ピースの瞬間を見せ、VICTORYを表示してよいかを取得する。
    /// </summary>
    internal bool PeaceShown { get; private set; }
    /// <summary>
    /// 人物、カメラ、検証済みTimelineを接続する。
    /// </summary>
    /// <param name="player">演出する人物</param>
    /// <param name="rig">現在のカメラ</param>
    /// <param name="timeline">共通の演出設定</param>
    internal PlayerVictorySequence(PlayerController player, PlayerCameraRig? rig, PlayerVictoryTimeline timeline) {

        this.player = player;
        this.rig = rig;
        this.timeline = timeline;
        previous = (player.ControlLocked, player.ExternallyInvulnerable, player.Motor.SuspendGravity);
        camera = new PlayerVictoryCamera(player, rig, timeline.RevealShot, timeline.FocusBone);

    }
    /// <summary>
    /// 操作を止め、必要なら正面へ回り込んでから腕を広げる。
    /// </summary>
    /// <param name="approach">通常カメラから正面への移動を先に行うか</param>
    internal void Start(bool approach = false) {

        player.SetControlLocked(true);
        player.ExternallyInvulnerable = true;
        player.Motor.SuspendGravity = true;
        player.SetCinematicPose(true);
        player.SetCinematicPaused(false);
        rig?.SetDirector(camera);
        if (approach) {

            player.SetExpressionOverride(null);
            player.PlayPose(timeline.WaitingClip, loop: true);
            camera.MoveTo(timeline.ApproachShot);

        }
        else {

            BeginReveal();

        }

    }
    /// <summary>
    /// 時刻を一度だけ進め、決めの寄り・笑顔・保持Poseへ順に切り替える。
    /// </summary>
    /// <param name="deltaSeconds">停止を除いた実時間</param>
    internal void Tick(float deltaSeconds) {

        if (disposed) {

            return;

        }
        if (!revealing) {

            if (rig is null || camera.IsMoveComplete) {

                BeginReveal();

            }
            return;

        }
        elapsed += deltaSeconds;
        if (!PeaceShown && elapsed >= timeline.PeaceAt / timeline.RevealSpeed) {

            PeaceShown = true;
            camera.CutTo(timeline.PeaceShot);
            camera.Punch(timeline.PunchShakeSeconds, timeline.PunchShakeAmplitude);
            player.SetExpressionOverride(timeline.Expression);

        }
        if (!looping && elapsed >= timeline.RevealSeconds / timeline.RevealSpeed) {

            looping = true;
            player.PlayPose(timeline.LoopClip, loop: true);

        }

    }
    /// <summary>
    /// 次のSceneへ入力停止や専用カメラを残さない。
    /// </summary>
    public void Dispose() {

        if (disposed) {

            return;

        }
        disposed = true;
        rig?.ReleaseDirector(camera);
        player.SetExpressionOverride(null);
        player.SetCinematicPose(false);
        player.SetControlLocked(previous.Locked);
        player.ExternallyInvulnerable = previous.Invulnerable;
        player.Motor.SuspendGravity = previous.Gravity;

    }
    /// <summary>
    /// 正面の構図が落ち着いてから腕を広げ始める。
    /// </summary>
    private void BeginReveal() {

        revealing = true;
        player.PlayPose(timeline.RevealClip, speed: timeline.RevealSpeed);
        camera.MoveTo(timeline.RevealShot);

    }

}
