using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最後のHPを削り切った時のせめぎあい（連打）の進行。バリアを張って咆哮し、その間に画面の外でPlayerを接点へ配置してから、押し合いを始める。
/// 押し合いは指示を見せる猶予を置いてから受け付ける。入力方式（連打）は入力担当が持ち、このStateは段階の進行と、判定の結果を各部品へ渡す。
/// 押し合いの間もバリアは残り、斧とPlayerの妖精が接点でぶつかる火花・衝撃波・妖精の流れを見せる。結果が出るとバリアを解く。
/// 勝てば撃破の演出へ、負ければボスが回復して戦闘が続く。押し合いの間はボスとPlayerの通常処理を止め、専用カメラで見せる。
/// </summary>
internal sealed class BossQteState : IBossState {

    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private QteStep _step;
    /// <summary>
    /// Enterで生成したせめぎあいの状態と入力方式を、以後の段階で使うためにまとめて保持する。
    /// </summary>
    private QteBound? _bound;
    /// <summary>
    /// 結果が出てからの経過秒数を保持する。
    /// </summary>
    private float _resultElapsed;
    /// <summary>
    /// 演出カメラをまだ解除していないかを保持する。
    /// </summary>
    private bool _cameraHeld;
    /// <summary>
    /// 押し合いのカメラを保持する。結果が出たら構図を切り替えるために使う。
    /// </summary>
    private ClashCameraShot? _clashShot;
    /// <summary>
    /// ボス・Player・接点の位置関係を保持する。
    /// </summary>
    private readonly ClashGeometry _geometry = new();
    /// <summary>
    /// 接点の火花と衝撃波のEffectを保持する。
    /// </summary>
    private readonly ClashSparks _sparks = new();
    /// <summary>
    /// Playerの押し合いのポーズと表情を保持する。
    /// </summary>
    private readonly ClashPlayerPose _pose = new();
    /// <summary>
    /// 接点へ流れ込む妖精を保持する。
    /// </summary>
    private readonly ClashFairyFlow _fairies = new();
    /// <summary>
    /// Enterで固定した押し合いの部品を取得する。Enter前に触れた場合は原因の分かる例外にする。
    /// </summary>
    private QteBound Bound => _bound ?? throw new InvalidOperationException("BossQteState is not entered.");

    /// <summary>
    /// せめぎあいの表示名を取得する。
    /// </summary>
    public string DisplayName => "Clash";
    /// <summary>
    /// せめぎあいの最中は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// せめぎあい中は既存のオーラの再生を保つ。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hold;
    /// <summary>
    /// ボスを無敵にし、Playerの操作を止め、カメラをボスだけへ切り替えてからPlayerを接点へ移し、咆哮を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        BossQteSettings qte = owner.Profile.Qte;
        owner.Strikes.Clear();
        owner.ScriptedInvulnerable = true;
        owner.BarrierActive = true;
        owner.Player.SetControlLocked(true);
        owner.Player.ExternallyInvulnerable = true;
        _resultElapsed = 0.0f;
        _pose.Reset();
        _clashShot = null;

        // Playerを映さないカメラへ切り替えたのと同じFrameで、接点の位置へ移す。画面の中で瞬間移動して見えない。
        Vector3 spot = _geometry.PlaceForClash(owner);
        owner.Motor.FaceImmediately(_geometry.Axis);
        if (owner.Target.IsAlive) {

            owner.Target.Motor.Teleport(spot + Vector3.UnitY * owner.Target.FootOffset);
            owner.Target.Motor.FaceImmediately(-_geometry.Axis);

        }

        owner.CameraRig?.SetDirector(new BossRoarCameraShot(owner.Profile.Camera.Roar, () => ClashGeometry.BossHead(owner), _geometry.Axis));
        _cameraHeld = true;
        // 負けた回数は再挑戦をまたいで持ち越す。押し戻しの速さはこの回数で決まる。
        ClashModel model = new(owner.ClashFailures.Count);
        QteInput input = QteInputRegistry.Create(qte);
        input.Prepare(model);
        _bound = new QteBound { Model = model, Input = input };
        _fairies.Begin(owner);
        _step = QteStep.Roar;
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.Roar));

    }
    /// <summary>
    /// 現在の段階を進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        // Playerが倒れたら、せめぎあいの途中でも敗北を優先する。結果の演出に入る前なら待機へ戻し、入っていれば結果の後に待機へ戻す。
        if (!owner.Target.IsAlive) {

            if (_step == QteStep.Clash) {

                BeginResult(owner, success: false);
                return;

            }

            if (_step == QteStep.Roar || _step == QteStep.Start) {

                owner.NextRecovery = owner.Phase.RecoverySeconds;
                owner.ChangeState(owner.IdleState);
                return;

            }

        }

        switch (_step) {

            case QteStep.Roar:
                if (owner.Timeline.Tick(deltaSeconds)) {

                    BeginStart(owner);

                }

                break;
            case QteStep.Start:
                GatherFairies(owner);
                if (owner.Timeline.Tick(deltaSeconds)) {

                    BeginClash(owner);

                }

                break;
            case QteStep.Clash:
                TickClash(owner);
                break;
            default:
                TickResult(owner, deltaSeconds);
                break;

        }

    }
    /// <summary>
    /// せめぎあいで張った全ての状態と演出を解除する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        _sparks.Stop(owner);
        _fairies.Release();
        owner.World?.Release(BossTimeLayers.Timing);
        owner.ScriptedInvulnerable = false;
        owner.BarrierActive = false;
        owner.Clash = null;
        owner.Timeline.Stop();
        _pose.Release(owner);
        owner.Player.SetControlLocked(false);
        owner.Player.ExternallyInvulnerable = false;
        owner.ReleaseCameraDirector();

    }
    /// <summary>
    /// 押し合いの接点を、照明へ渡す位置として返す。押し合いの段階でない時はnull。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>押し合いの接点。火花のない時はnull</returns>
    public Vector3? LightContact(BossController owner) => _step == QteStep.Clash ? _geometry.Contact(owner) : null;
    /// <summary>
    /// 今回のNative Animation後の接点へ火花と妖精の流れを合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void LateSync(BossController owner) {

        if (_step != QteStep.Clash || _bound is null) {

            return;

        }

        _sparks.Move(owner, _geometry);
        GatherFairies(owner);

    }

    /// <summary>
    /// 斧を押し付ける段階へ移る。カメラを押し合いの構図へ切り替え、Playerに押し合いのポーズと表情を与える。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginStart(BossController owner) {

        _step = QteStep.Start;
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.ClashStart));
        GatherFairies(owner);
        _clashShot = new ClashCameraShot(owner.Profile.Camera.Clash, Bound.Model, () => _geometry.Contact(owner), () => ClashGeometry.BossHead(owner), () => ClashGeometry.PlayerHead(owner), _geometry.BossFoot, owner.Target.Position, owner.Target.Motor.ArenaRadius);
        owner.CameraRig?.SetDirector(_clashShot);
        _pose.Start(owner);

    }
    /// <summary>
    /// 押し合いを始める。ClashのAnimation、開始前の猶予、接点の火花を用意する。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginClash(BossController owner) {

        _step = QteStep.Clash;
        owner.Timeline.Stop();
        owner.Animator.Play(new AnimationPlayback() { Clip = owner.Profile.Model.ClashLoopClip, Restart = true, Loop = true, Speed = 1.0f });
        Bound.Model.BeginIntro(owner.Profile.Qte.IntroSeconds);
        _clashShot?.Reframe();
        owner.Clash = Bound.Model;
        _sparks.Start(owner, _geometry);

    }
    /// <summary>
    /// 押し合いを1Frame進める。猶予中は入力を数えず、入力が始まったら連打の入力方式に任せて、ゲージが片方へ振り切れたら結果の段階へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickClash(BossController owner) {

        ClashModel model = Bound.Model;
        float delta = owner.RealDelta;
        ClashInput input = owner.ClashInputReader.Read();
        model.Gamepad = input.Gamepad;
        model.Advance(delta, owner.Profile.Qte.PulseDecayPerSecond);
        if (model.IntroActive) {

            // 猶予中の入力は数えない。ゲージも減らさない。
            model.TickIntro(delta);
            UpdateScene(owner, model, delta);
            return;

        }

        Bound.Input.Update(model, input, delta);
        UpdateScene(owner, model, delta);
        if (model.Succeeded) {

            BeginResult(owner, success: true);

        }
        else if (model.Failed) {

            // 押し負けたので、次の挑戦で押し戻しを弱めるために数える。Playerが倒れた負けは数えない。
            owner.ClashFailures.Record();
            BeginResult(owner, success: false);

        }

    }
    /// <summary>
    /// 押し合いの見た目（火花、妖精、Playerの表情）を現在のモデルへ合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="model">押し合いの状態</param>
    /// <param name="delta">このFrameで進める実時間の秒数</param>
    private void UpdateScene(BossController owner, ClashModel model, float delta) {

        _sparks.Move(owner, _geometry);
        ReactToJudge(owner, model);
        // 押し続けている間の衝撃波の拍。拍が鳴ったら数え、白い輪の表示が増えた分を読めるようにする。
        if (_sparks.TickShockwaves(owner, _geometry, delta)) {

            model.RecordShockBeat();

        }
        GatherFairies(owner);
        _pose.Tick(owner, delta);

    }
    /// <summary>
    /// 押した回数ごとに、火花と衝撃波、Playerの表情を出す。押し続けると短いスローを入れる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="model">押し合いの状態</param>
    private void ReactToJudge(BossController owner, ClashModel model) {

        BossQteSettings qte = owner.Profile.Qte;
        foreach (ClashJudgeEvent judge in model.JudgeEvents) {

            if (judge.Judge != ClashJudge.Correct) {

                continue;

            }

            // 衝撃波の拍が鳴った時だけ、火花と白い輪を出す。押すたびには出さない。
            if (_sparks.NotePress(owner, _geometry)) {

                model.RecordShockBeat();

            }
            _pose.ShowJudge(owner, true);
            if (model.Streak % qte.StreakSlowEvery == 0) {

                // 押し続けた時だけ、世界の時間を一瞬遅くして手応えを出す。入力の時計は実時間のまま進む。
                owner.World?.Slow(BossTimeLayers.Timing, qte.StreakSlowScale, qte.StreakSlowSeconds, qte.SlowEaseSeconds);

            }

        }

    }
    /// <summary>
    /// 結果を確定する。勝てば撃破の演出へ渡し、負ければボスがHPを回復して勝ち誇る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="success">Playerが押し勝ったか</param>
    private void BeginResult(BossController owner, bool success) {

        BossEffectSettings effects = owner.Profile.Effects;
        owner.World?.Release(BossTimeLayers.Timing);
        _sparks.Stop(owner);
        owner.BarrierActive = false;
        owner.Clash = null;
        _fairies.Release();
        owner.Player.ExternallyInvulnerable = false;
        _resultElapsed = 0.0f;
        _clashShot?.ShowResult();
        if (success) {

            owner.Effects.Spawn(effects.ClashBurst, _geometry.Contact(owner), scale: effects.ClashSparksScale);
            ClearEncounterEffects(owner);
            // 勝ちは専用の連続演出へ渡す。古い結果Clipと死亡演出は重ねない。
            owner.ChangeState(owner.FinisherState);
            return;

        }

        _step = QteStep.Lost;
        // Playerが倒れている時は、回復せず、死亡中の表情を上書きしない。
        if (owner.Target.IsAlive) {

            owner.Health.Set(ClashOutcome.HealthAfterFailure(owner.Health.Current, owner.Health.Maximum, owner.Profile.Qte.BossRecoverRatio, owner.Stages.Ceiling(owner.StageIndex)));
            _pose.ShowLose(owner);

        }

        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.ClashWin));

    }
    /// <summary>
    /// 次の戦闘へ持ち越さない敵の蓄積・拘束・デバフを消す。HPやPlayerのスキル残量は戻さない。
    /// </summary>
    /// <param name="owner">ボス</param>
    private static void ClearEncounterEffects(BossController owner) {

        owner.Defense.Reset();
        owner.Player.ClearEncounterEffects();
        owner.Debuffs.Clear();
        owner.Motor.ClearPositionHolds();

    }
    /// <summary>
    /// 結果の演出（ボスの動作）を進め、終わったら待機へ戻る。演出カメラは設定した秒数後に解除する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    private void TickResult(BossController owner, float deltaSeconds) {

        _resultElapsed += owner.RealDelta;
        if (_cameraHeld && _resultElapsed >= owner.Profile.Qte.CameraReleaseSeconds) {

            owner.ReleaseCameraDirector();
            _cameraHeld = false;

        }

        if (!owner.Timeline.Tick(deltaSeconds)) {

            return;

        }

        owner.NextRecovery = owner.Phase.RecoverySeconds;
        owner.ChangeState(owner.IdleState);

    }
    /// <summary>
    /// 参加中の妖精を、現在の接点と入力の押し込み演出へ合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void GatherFairies(BossController owner) => _fairies.Gather(owner, _geometry, _bound?.Model.PressPulse ?? 0.0f);
    /// <summary>
    /// せめぎあいの進行段階。
    /// </summary>
    private enum QteStep {

        /// <summary>
        /// バリアを張って咆哮する。カメラはボスだけを映し、その間にPlayerを接点へ配置する。
        /// </summary>
        Roar,
        /// <summary>
        /// 斧を押し付けて、妖精が受け止める。
        /// </summary>
        Start,
        /// <summary>
        /// 押し合い。猶予のあと、ゲージが振り切れるまで入力を受け付ける。
        /// </summary>
        Clash,
        /// <summary>
        /// ボスが押し勝ち、Playerが吹き飛ばされる。
        /// </summary>
        Lost

    }

    /// <summary>
    /// Enterで生成したせめぎあいの状態と入力方式をまとめる。
    /// </summary>
    private sealed class QteBound {

        /// <summary>
        /// せめぎあいの状態（ゲージ・猶予・押した回数）を取得する。
        /// </summary>
        internal required ClashModel Model { get; init; }
        /// <summary>
        /// せめぎあいの入力方式を取得する。
        /// </summary>
        internal required QteInput Input { get; init; }

    }

}
