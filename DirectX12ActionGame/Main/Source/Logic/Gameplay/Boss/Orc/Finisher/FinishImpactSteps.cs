using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 入力成功から顔へ寄り、一度だけ右掌を突き出す。
/// </summary>
internal sealed class FinishReleaseStep : FinishTimedStep {

    /// <summary>
    /// 背後に集まる妖精の担当を保持する。
    /// </summary>
    private readonly OrcFinisherFairies _fairies;
    /// <summary>
    /// 掌打の開始時まで進んだ周回時計を保持する。
    /// </summary>
    private float _gatherStart;
    /// <summary>
    /// 顔を見せる間を終え、掌打の再生を開始したかを保持する。
    /// </summary>
    private bool _releaseStarted;

    /// <summary>
    /// 顔を見せる間と、掌打の放出時刻までを合わせた秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.Settings.Timing.FaceHold + Actors.Settings.Timing.LaunchAt;

    /// <summary>
    /// 表情・掌打・光の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    /// <param name="fairies">妖精の飛行</param>
    internal FinishReleaseStep(OrcFinisherActors actors, OrcFinisherCamera camera, OrcFinisherFairies fairies) : base(actors, camera) {

        _fairies = fairies;

    }
    /// <summary>
    /// 顔へ切り替え、開口した真剣な表情と掌打の始点を見せてから再生を待つ。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _gatherStart = _fairies.GatherElapsed;
        _releaseStarted = false;
        Actors.Player.SetExpressionOverride(Actors.Settings.ReleaseExpression);
        Actors.Player.HoldPose(Actors.Settings.Clips.Release, 0);
        Camera.CutTo("face", () => Camera.Face() - Vector3.UnitY * Actors.Boss.Encounter.Qte.PlayerFaceOffsetY);

    }
    /// <summary>
    /// 顔を見せる間が終わってから掌打を一度だけ再生し、Clip内の放出時刻で次へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実秒数</param>
    /// <returns>掌打が放出時刻まで進んだか</returns>
    public override bool Tick(float deltaSeconds) {

        base.Tick(deltaSeconds);
        if (!_releaseStarted && Elapsed >= Actors.Settings.Timing.FaceHold) {

            Actors.PlayerPose(Actors.Settings.Clips.Release);
            _releaseStarted = true;

        }
        return Elapsed >= Duration;

    }
    /// <summary>
    /// 顔を見せている途中の中断でも演出の再生停止を残さない。
    /// </summary>
    public override void Exit() => Actors.Player.SetCinematicPaused(false);
    /// <summary>
    /// 放出の瞬間までは背後の妖精群を維持する。
    /// </summary>
    public override void Sync() => _fairies.Gather(_gatherStart + Elapsed);

}

/// <summary>
/// 掌を離れた妖精が胸へ到着するまで、両者を同じ構図で見せる。
/// </summary>
internal sealed class FinishFlightStep : FinishTimedStep {

    /// <summary>
    /// 妖精の飛行担当を保持する。
    /// </summary>
    private readonly OrcFinisherFairies _fairies;
    /// <summary>
    /// 描画後の手から発射済みかを保持する。
    /// </summary>
    private bool _launched;

    /// <summary>
    /// 胸へ届くまでの秒数を取得する。
    /// </summary>
    protected override float Duration => Actors.Settings.Timing.Flight;

    /// <summary>
    /// 空中の飛行と構図を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    /// <param name="fairies">妖精の飛行</param>
    internal FinishFlightStep(OrcFinisherActors actors, OrcFinisherCamera camera, OrcFinisherFairies fairies) : base(actors, camera) {

        _fairies = fairies;

    }
    /// <summary>
    /// 顔から斜め上方の両者が見える構図へ切り替える。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _launched = false;
        Camera.CutTo("flight", () => (Actors.Boss.AimPoint + _fairies.FlightFocus) * 0.5f, anchor: () => Actors.Boss.AimPoint);

    }
    /// <summary>
    /// 描画同期後に飛行時計を進め、到達した一回だけ次へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>胸へ到着したか</returns>
    public override bool Tick(float deltaSeconds) {

        if (!_launched) {

            return false;

        }

        bool finished = base.Tick(deltaSeconds);
        if (finished) {

            _fairies.Fly(Duration);

        }
        return finished;

    }
    /// <summary>
    /// 発射時の右掌を実際のPoseから固定して飛行を更新する。
    /// </summary>
    public override void Sync() {

        if (!_launched) {

            _fairies.Launch();
            _launched = true;

        }

        _fairies.Fly(Elapsed);

    }

}

/// <summary>
/// 胸への命中、短い停止、自然な降下、着地と片膝の構え、倒れ込みの完了に合わせた立ち上がりまでを担当し、勝利の演出へ渡す。
/// </summary>
internal sealed class FinishDeathStep : IFinisherStep {

    /// <summary>
    /// 命中後の進行段階。順に進み、戻ることはない。
    /// </summary>
    private enum DeathPhase {

        /// <summary>
        /// 命中の短い停止の最中。
        /// </summary>
        HitStop,
        /// <summary>
        /// 停止を解いて降下し、着地を待つ。
        /// </summary>
        Descend,
        /// <summary>
        /// 着地した直後で、片膝の姿勢を指定時刻まで待つ。
        /// </summary>
        Landed,
        /// <summary>
        /// 片膝の姿勢を指定時刻で止めて保つ。
        /// </summary>
        Kneel,
        /// <summary>
        /// 倒れ込みの完了を待ってから立ち上がり、正面へ寄る。
        /// </summary>
        Rise,
        /// <summary>
        /// 立ち上がりの後、カメラの移動を待つ待機Clipで呼吸させる。
        /// </summary>
        Settle

    }

    /// <summary>
    /// 俳優を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    private readonly OrcFinisherCamera _camera;
    /// <summary>
    /// 通常追従へ返す妖精を保持する。
    /// </summary>
    private readonly OrcFinisherFairies _fairies;
    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private DeathPhase _phase;
    /// <summary>
    /// 命中からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 着地Clipを開始してからの実時間を保持する。
    /// </summary>
    private float _sinceLanded;
    /// <summary>
    /// 命中の寄りから着地を収める引きへ移ったかを保持する。並行して進む出来事。
    /// </summary>
    private bool _wide;
    /// <summary>
    /// ボスの倒れ込みが完了したかを保持する。並行して進む出来事。
    /// </summary>
    private bool _fallen;

    /// <summary>
    /// 命中後の担当を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    /// <param name="fairies">妖精の飛行</param>
    internal FinishDeathStep(OrcFinisherActors actors, OrcFinisherCamera camera, OrcFinisherFairies fairies) {

        _actors = actors;
        _camera = camera;
        _fairies = fairies;

    }
    /// <summary>
    /// 到達した胸へ命中を一回だけ出し、既存Deathの接地時刻を維持する。
    /// </summary>
    public void Enter() {

        _elapsed = _sinceLanded = 0;
        _phase = DeathPhase.HitStop;
        _wide = _fallen = false;
        OrcBossController boss = _actors.Boss;
        _fairies.Impact();
        _camera.MoveTo("impact", () => _actors.Boss.AimPoint);
        _camera.Impact();
        boss.Timeline.Start(ActionTimeline.Load(boss.AssetManager, boss.Profile.Timelines.Death));
        boss.Animator.SetPaused(true);
        _actors.Player.SetCinematicPaused(true);
        _fairies.ReturnFlights();

    }
    /// <summary>
    /// 停止後に降下を始め、着地後は片膝の構えで止め、倒れ込みの完了と最短時間を待って立ち上がる。立ち上がりの終わりで勝利の演出へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>着地と立ち上がりの時間が終わったか</returns>
    public bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        OrcFinishTiming timing = _actors.Settings.Timing;
        if (_elapsed < timing.HitStop) {

            return false;

        }

        if (_phase == DeathPhase.HitStop) {

            ReleaseFromHitStop();

        }
        if (!_wide && _elapsed >= _actors.Settings.Shots["impact"].TravelSeconds) {

            _wide = true;
            _camera.MoveTo("pair", () => _actors.Boss.AimPoint, pair: true);

        }

        // 停止解除からの経過でスロー倍率を求め、ボスの倒れ込みだけへ適用する。
        float slowScale = DeathSlowScale(_elapsed - timing.HitStop, timing);
        _actors.BossAnimationScale = slowScale;

        float k = Math.Clamp((_elapsed - timing.HitStop) / timing.Land, 0, 1);
        TickDescent(k, deltaSeconds);
        if (_phase >= DeathPhase.Landed) {

            _sinceLanded += deltaSeconds;

        }
        TryHoldKneel(timing);
        // 勝利の演出へ渡した後も、倒れ込みが終わるまでVictoryStepが同じ時間倍率で進める。
        if (!_fallen) {

            _fallen = _actors.TickBossFall(deltaSeconds);

        }
        TryRise(timing);
        TrySettle();
        return _phase >= DeathPhase.Rise && (_phase == DeathPhase.Settle || _actors.Player.IsPoseFinished) && _camera.IsMoveComplete;

    }
    /// <summary>
    /// 停止を解き、両者の一時停止を解除する。
    /// </summary>
    private void ReleaseFromHitStop() {

        _phase = DeathPhase.Descend;
        _actors.Boss.Animator.SetPaused(false);
        _actors.Player.SetCinematicPaused(false);

    }
    /// <summary>
    /// 降下の位置を進め、到達したら着地の処理へ移る。
    /// </summary>
    /// <param name="k">降下の進行率（0から1）</param>
    /// <param name="deltaSeconds">実時間</param>
    private void TickDescent(float k, float deltaSeconds) {

        if (_phase != DeathPhase.Descend) {

            return;

        }

        _actors.MovePlayer(Vector3.Lerp(_actors.Airborne, _actors.Landing, k * k));
        if (k >= 1) {

            Land(deltaSeconds);

        }

    }
    /// <summary>
    /// 着地のClipと構図を始め、位置の上書きを終えて通常の接地を先に確定させる。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    private void Land(float deltaSeconds) {

        _phase = DeathPhase.Landed;
        _actors.Player.PlayFootstep();
        _actors.PlayerPose(_actors.Settings.Clips.HeroLand);
        _actors.Player.SetExpressionOverride(null);
        // 地上へ着いた後は位置の上書きを終え、通常の接地を先に確定させる。
        _actors.Player.Motor.SuspendGravity = false;
        _actors.Player.Motor.StepVertical(deltaSeconds);
        // 着地後は向きを変えず、片膝をつく低い側面の構図へ移る。
        _camera.MoveTo("kneel", () => _actors.Player.AimPoint);

    }
    /// <summary>
    /// 着地Clipの指定時刻で止め、片膝をついた姿勢を解放まで保つ。
    /// </summary>
    /// <param name="timing">時間設定</param>
    private void TryHoldKneel(OrcFinishTiming timing) {

        if (_phase != DeathPhase.Landed || _sinceLanded < timing.KneelHoldTime) {

            return;

        }

        _phase = DeathPhase.Kneel;
        _actors.Player.HoldPose(_actors.Settings.Clips.HeroLand, timing.KneelHoldTime);

    }
    /// <summary>
    /// 倒れ込みの完了と最短時間を満たしたら、Playerの向きを保ち、立ち上がりとカメラの正面への回り込みを同時に始める。
    /// </summary>
    /// <param name="timing">時間設定</param>
    private void TryRise(OrcFinishTiming timing) {

        if (_phase != DeathPhase.Kneel || !_fallen || _sinceLanded < timing.KneelMinSeconds) {

            return;

        }

        _phase = DeathPhase.Rise;
        _actors.Player.SetCinematicPaused(false);
        _camera.MoveTo("standUp", () => _actors.Player.AimPoint);

    }
    /// <summary>
    /// 立ち上がりがカメラの移動より先に終わったら、止まった姿勢で待たせず待機Clipで呼吸させる。
    /// </summary>
    private void TrySettle() {

        if (_phase != DeathPhase.Rise || !_actors.Player.IsPoseFinished || _camera.IsMoveComplete) {

            return;

        }

        _phase = DeathPhase.Settle;
        _actors.PlayerPose(_actors.Settings.Clips.Settle, loop: true);

    }

    /// <summary>
    /// 停止解除からの経過に応じた倒れ込みの再生速度倍率を返す。
    /// </summary>
    /// <param name="seconds">停止解除からの実秒数</param>
    /// <param name="timing">時間設定</param>
    /// <returns>再生速度の倍率</returns>
    private static float DeathSlowScale(float seconds, OrcFinishTiming timing) {

        // スロー区間は一定、その後はsmoothstepで通常速度へ戻す。
        float eased = Math.Clamp((seconds - timing.DeathSlowSeconds) / timing.DeathSlowEaseSeconds, 0, 1);
        float smooth = GameMath.SmoothStep(eased);
        return timing.DeathSlowScale + (1 - timing.DeathSlowScale) * smooth;

    }
    /// <summary>
    /// 命中後の妖精は通常の追従へ返しているため同期を持たない。
    /// </summary>
    public void Sync() {

    }
    /// <summary>
    /// 中断時にも停止と一時停止を解除する。ボスの時間倍率は勝利の演出まで引き継ぐため変更しない。
    /// </summary>
    public void Exit() {

        _actors.Boss.Animator.SetPaused(false);
        _actors.Player.SetCinematicPaused(false);

    }

}
