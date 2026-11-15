using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実時間の段階に共通する時計と俳優・構図だけを保持する。
/// </summary>
internal abstract class FinishTimedStep : ISequenceStep {

    /// <summary>
    /// 演出の俳優を保持する。
    /// </summary>
    protected readonly OrcFinisherActors Actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    protected readonly OrcFinisherCamera Camera;
    /// <summary>
    /// この段階の実時間を保持する。
    /// </summary>
    protected float Elapsed;

    /// <summary>
    /// この段階の秒数を取得する。
    /// </summary>
    protected abstract float Duration { get; }
    /// <summary>
    /// 0から1の進行度を取得する。
    /// </summary>
    protected float Progress => Math.Clamp(Elapsed / Duration, 0, 1);

    /// <summary>
    /// 共通の俳優と構図を受け取る。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    protected FinishTimedStep(OrcFinisherActors actors, OrcFinisherCamera camera) {

        Actors = actors;
        Camera = camera;

    }
    /// <summary>
    /// 時計を初期化する。
    /// </summary>
    public virtual void Enter() => Elapsed = 0;
    /// <summary>
    /// 時計を進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>この段階が終了したか</returns>
    public virtual bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        return Elapsed >= Duration;

    }
    /// <summary>
    /// 骨の同期が必要な段階だけ上書きする。
    /// </summary>
    public virtual void Sync() {

    }
    /// <summary>
    /// 段階固有の解放が必要な時だけ上書きする。
    /// </summary>
    public virtual void Exit() {

    }

}

/// <summary>
/// 通常のジャスト回避と同じ動きで、ボスを向いたまま真後ろへ下がる。
/// </summary>
internal sealed class FinishDodgeStep : FinishTimedStep {

    /// <summary>
    /// 自動回避の秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.DodgeTimeline.Duration;

    /// <summary>
    /// 共通の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishDodgeStep(OrcFinisherActors actors, OrcFinisherCamera camera) : base(actors, camera) {

    }
    /// <summary>
    /// 既存の反応のうち演出だけを開始する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Actors.Player.Sounds?.Play("player_dodge", Actors.Player.Position);
        Camera.Freeze();
        Actors.Player.ShowCinematicDodge(Actors.Boss);
        Actors.BossAnimationScale = Actors.Boss.TimeScale;
        Actors.PlayerPose(Actors.DodgeTimeline.Animation);
        Actors.Player.Motor.FaceImmediately(-Actors.ApproachAxis);

    }
    /// <summary>
    /// 後方への移動窓と回転の全尺を終えてから、高速移動へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>回避区間を通過したか</returns>
    public override bool Tick(float deltaSeconds) {

        bool finished = base.Tick(deltaSeconds);
        Actors.MovePlayer(Actors.DodgePosition(Math.Min(Elapsed, Duration)));
        Actors.BossAnimationScale = Actors.Boss.TimeScale;
        return finished;

    }

}

/// <summary>
/// 回避後にボスの背後へ高速移動し、到着した背中を一拍だけ見せる。
/// </summary>
internal sealed class FinishPassStep : FinishTimedStep {

    /// <summary>
    /// 背後へ到着して後方カメラへ切り替えたかを保持する。
    /// </summary>
    private bool _arrived;

    /// <summary>
    /// 背後への移動秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.Settings.Timing.Pass + Actors.Settings.Timing.ArrivalHold;

    /// <summary>
    /// 共通の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishPassStep(OrcFinisherActors actors, OrcFinisherCamera camera) : base(actors, camera) {

    }
    /// <summary>
    /// 到着時の向きへ先に合わせ、回避の構図から高速移動を見せる。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _arrived = false;
        Actors.Player.Sounds?.Play("player_dodge", Actors.Player.Position);
        Actors.Player.Motor.FaceImmediately(Actors.Boss.Position - Actors.Takeoff);
        Actors.Player.HoldPose(Actors.Settings.Clips.Arrival, Actors.Settings.Clips.ArrivalTime);

    }
    /// <summary>
    /// 後退完了位置から一気にボスの背後へ進み、到着時に後方の構図を確定する。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>離陸位置へ着いたか</returns>
    public override bool Tick(float deltaSeconds) {

        bool finished = base.Tick(deltaSeconds);
        float progress = Math.Clamp(Elapsed / Actors.Settings.Timing.Pass, 0, 1);
        // 途中の姿が読める時間を確保し、中盤で加速して到着の構えへ止める。
        float travel = GameMath.SmoothStep(progress);
        Actors.MovePlayer(Actors.Bypass(travel));
        if (!_arrived && progress >= 1) {

            _arrived = true;
            Actors.Player.PlayFootstep();
            Vector3 arrivalLook = Actors.Player.AimPoint;
            Camera.CutTo("arrival", () => arrivalLook);

        }
        Actors.BossAnimationScale = Actors.Boss.TimeScale;
        return finished;

    }
    /// <summary>
    /// 跳躍への移行と中断の両方で到着Poseの保持を解除する。
    /// </summary>
    public override void Exit() => Actors.Player.SetCinematicPaused(false);

}

/// <summary>
/// 背後からボスの頭上へ跳び、空中の構えへ移る。
/// </summary>
internal sealed class FinishRiseStep : FinishTimedStep {

    /// <summary>
    /// 踏み切りを終え、空中のClipへ移ったかを保持する。
    /// </summary>
    private bool _launched;

    /// <summary>
    /// 跳躍秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.Settings.Timing.Jump;

    /// <summary>
    /// 踏み切り・上昇と構図の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    internal FinishRiseStep(OrcFinisherActors actors, OrcFinisherCamera camera) : base(actors, camera) {

    }
    /// <summary>
    /// 既存の踏み切りClipを再生し、上昇を見上げる構図へ渡す。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Actors.Player.Motor.FaceImmediately(Actors.Boss.Position - Actors.Takeoff);
        Actors.PlayerPose(Actors.Settings.Clips.Takeoff);
        _launched = false;
        Actors.Player.SetExpressionOverride(Actors.Settings.ChargeExpression);
        Camera.MoveTo("jump", () => Actors.Player.AimPoint,
            anchor: () => Actors.Takeoff + Vector3.UnitY * (Actors.Player.Settings.AimHeight + (Actors.Player.Position.Y - Actors.Takeoff.Y) * 0.35f));

    }
    /// <summary>
    /// 頂点で速度が落ちる連続した上昇を進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>空中の構えへ着いたか</returns>
    public override bool Tick(float deltaSeconds) {

        bool finished = base.Tick(deltaSeconds);
        if (!_launched && Elapsed >= Actors.Settings.Timing.Takeoff) {

            _launched = true;
            Actors.Player.PlayFootstep();
            Actors.PlayerPose(Actors.Settings.Clips.Jump);

        }
        float progress = Math.Clamp((Elapsed - Actors.Settings.Timing.Takeoff) / (Duration - Actors.Settings.Timing.Takeoff), 0, 1);
        float k = progress * (2 - progress);
        Actors.MovePlayer(Vector3.Lerp(Actors.Takeoff, Actors.Airborne, k));
        Actors.BossAnimationScale = Actors.Boss.TimeScale;
        return finished;

    }

}
