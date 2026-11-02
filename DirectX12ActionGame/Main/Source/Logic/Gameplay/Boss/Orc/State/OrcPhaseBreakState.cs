using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPの区切り（最後の形態の前）で入る演出。ボスは膝をついて待ち、Playerの攻撃ボタンで決めの一撃へ入る。
/// Playerは構えを見せながらボスのあごの真下へ滑り、アッパーで跳んで右拳から顎へ妖精の束を撃ち込んでボスをのけぞらせ、覚醒の演出へ渡す。
/// 膝つき中は時間制限を持たず、Playerは通常どおり動ける。決めの一撃の間だけ操作を止め、黒帯を出す。
/// </summary>
internal sealed class OrcPhaseBreakState : IOrcBossState {

    /// <summary>
    /// 現在の進行段階を保持する。
    /// </summary>
    private PhaseBreakStep _step;
    /// <summary>
    /// 決めの一撃を始めてからの経過秒数（ヒットストップ中は進まない）を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 妖精の束を放ったかを保持する。
    /// </summary>
    private bool _launched;
    /// <summary>
    /// のけぞりの再生が終わったかを保持する。
    /// </summary>
    private bool _recoilPlayed;
    /// <summary>
    /// のけぞりの後の残り秒数を保持する。
    /// </summary>
    private float _recoilRemaining;
    /// <summary>
    /// 命中後の時間の遅れを、ヒットストップが終わってから始めたかを保持する。
    /// </summary>
    private bool _impactSlowStarted;
    /// <summary>
    /// 命中後にボスが離れ始めてからの実時間の秒数を保持する。
    /// </summary>
    private float _knockElapsed;
    /// <summary>
    /// 離れ始める時のボスの足元の位置を保持する。
    /// </summary>
    private Vector3 _knockStart;
    /// <summary>
    /// ボスがPlayerから離れる水平方向を保持する。
    /// </summary>
    private Vector3 _knockDirection;
    /// <summary>
    /// Playerをボスの正面へ滑らせ、踏み切りの足元を配置する部品を保持する。
    /// </summary>
    private readonly PhaseBreakApproach _approach = new();
    /// <summary>
    /// 踏み切ってから着地までの放物線の進行を保持する。踏み切りの時に作る。
    /// </summary>
    private ParabolicHop? _hop;
    /// <summary>
    /// 頭の上の攻撃ボタンの案内の位置を求める部品を保持する。Enter時に作る。
    /// </summary>
    private PhaseBreakPrompt? _prompt;
    /// <summary>
    /// 決めの一撃の構図を保持する。接近の時に作り、終わりに解除する。
    /// </summary>
    private PhaseBreakCameraShot? _shot;
    /// <summary>
    /// 右拳から顎へ撃ち出す妖精の束を保持する。決めの一撃の開始時に作り、後続の到達と軌跡の保持、または演出終了で破棄する。
    /// </summary>
    private FairyBoltStream? _bolts;
    /// <summary>
    /// 周回妖精の表示を拳の見える明るさへそろえ、終了時に元へ戻す担当を保持する。
    /// </summary>
    private readonly PhaseBreakFairyPresentation _fairyPresentation = new();
    /// <summary>
    /// 踏み切りから命中の後まで、Playerの右拳にまとわせる属性の光を保持する。
    /// </summary>
    private readonly PhaseBreakFistGlow _fistGlow = new();
    /// <summary>
    /// 溜めの構図の間だけ、ボスの描画を消しているかを保持する。消した時に立て、戻す時に下ろす。
    /// </summary>
    private bool _bodyHidden;
    /// <summary>
    /// 演出の間だけ止めた、PlayerとボスのBody Separationの元の値を保持する。止めていなければnull。
    /// </summary>
    private (bool Player, bool Boss)? _savedSeparation;
    /// <summary>
    /// のけぞりの後、強化のある形態へ進む時に入る覚醒の状態を保持する。
    /// </summary>
    private readonly OrcEmpowerState _empower;

    /// <summary>
    /// 表示用の状態名を取得する。
    /// </summary>
    public string DisplayName => "PhaseBreak";
    /// <summary>
    /// 溜めの構図の間だけ、ボスのオーラを出さない。それ以外は通常どおり追従させる。
    /// </summary>
    public BossAuraMode AuraMode => _bodyHidden ? BossAuraMode.Hidden : BossAuraMode.Follow;
    /// <summary>
    /// 膝をついている間も演出の間も、被弾の反応を受けない。HPは区切りのまま止める。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 入力待ちとアッパーの演出を戦闘時間へ含めない。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <returns>常にfalse</returns>
    public bool CountsBattleTime(OrcBossController owner) => false;
    /// <summary>
    /// 崩れからのBreakへは移らない。
    /// </summary>
    public bool AcceptsBreak => false;

    /// <summary>
    /// のけぞりの後に入る覚醒の状態を受け取る。
    /// </summary>
    /// <param name="empower">強化のある形態へ進む時の覚醒の状態</param>
    internal OrcPhaseBreakState(OrcEmpowerState empower) {

        ArgumentValidation.NotNull(empower);
        _empower = empower;

    }

    /// <summary>
    /// 膝をついて崩れるTimelineを再生し、被弾を受けないよう無敵にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(OrcBossController owner) {

        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        owner.Strikes.Clear();
        owner.ScriptedInvulnerable = true;
        _step = PhaseBreakStep.Kneel;
        _elapsed = 0.0f;
        _launched = false;
        _hop = null;
        _recoilPlayed = false;
        _recoilRemaining = settings.RecoilSeconds;
        Camera camera = owner.Scene.GetComponents<Camera>().FirstOrDefault() ?? throw new InvalidOperationException("OrcPhaseBreakStateにはシーン内のCameraが必要です。");
        _prompt = new PhaseBreakPrompt(camera, settings.PromptHeight);
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.BreakDown));

    }
    /// <summary>
    /// 膝つき、案内の待ち、決めの一撃、のけぞりの順に進める。Playerが倒れたら中断して待機へ戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(OrcBossController owner, float deltaSeconds) {

        if (!owner.Target.IsAlive && _step != PhaseBreakStep.Recoil) {

            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);
            return;

        }

        switch (_step) {

            case PhaseBreakStep.Kneel:
                if (owner.Timeline.Tick(deltaSeconds)) {

                    BeginPrompt(owner);

                }

                break;
            case PhaseBreakStep.Prompt:
                TickPrompt(owner);
                break;
            case PhaseBreakStep.Ready:
                TickReady(owner, deltaSeconds);
                break;
            case PhaseBreakStep.Strike:
                TickStrike(owner, deltaSeconds);
                break;
            default:
                TickRecoil(owner, deltaSeconds);
                break;

        }

    }
    /// <summary>
    /// Nativeの現在Frameの拳が確定してから、妖精の放出を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void LateSync(OrcBossController owner) {

        if (_step == PhaseBreakStep.Strike && !_launched && _elapsed >= owner.Encounter.PhaseBreak.ReleaseSeconds) {

            Launch(owner, owner.Encounter.PhaseBreak);

        }

    }
    /// <summary>
    /// 案内・黒帯・構図・操作の停止、妖精の束を元に戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(OrcBossController owner) {

        owner.Timeline.Stop();
        _fairyPresentation.Dispose();
        _fistGlow.Stop();
        owner.World?.Release(BossTimeLayers.PhaseBreakImpact);
        owner.ActionPrompt = null;
        owner.ScriptedInvulnerable = false;
        owner.Player.SetCinematicPose(false);
        owner.Player.SetExpressionOverride(null);
        owner.Player.SetControlLocked(false);
        owner.Player.ExternallyInvulnerable = false;
        RestoreBodySeparation(owner);
        SetBodyHidden(owner, false);
        owner.ReleaseCameraDirector();
        _shot = null;
        _hop = null;
        _bolts?.Dispose();
        _bolts = null;

    }

    /// <summary>
    /// ボスの描画を消す・戻す。描画だけを切り替え、Animation・判定・Effectの更新は続ける。オーラは描画の状態に合わせて出し入れする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="hidden">描画を消すならtrue</param>
    private void SetBodyHidden(OrcBossController owner, bool hidden) {

        if (_bodyHidden == hidden) {

            return;

        }

        _bodyHidden = hidden;
        owner.SetBodyRendering(!hidden);

    }
    /// <summary>
    /// 膝つき完了時の顎から踏み切り位置を固定し、膝つきの姿勢で入力を待つ。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginPrompt(OrcBossController owner) {

        _step = PhaseBreakStep.Prompt;
        owner.Timeline.Stop();
        owner.Animator.Play(new AnimationPlayback() { Clip = owner.Profile.Model.BreakLoopClip, Restart = true,
            Loop = true, Speed = 1.0f });
        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        _approach.Capture(owner, PhaseBreakPoints.Chin(owner, settings), settings.ApproachChinOffset);

    }
    /// <summary>
    /// 案内を頭の上へ置き、Playerの攻撃ボタンが押されたら決めの一撃へ入る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickPrompt(OrcBossController owner) {

        ClashInput input = owner.ClashInputReader.Read();
        owner.ActionPrompt = _prompt?.Locate(owner, input.Gamepad);
        if (input.AttackPressed) {

            BeginStrike(owner);

        }

    }
    /// <summary>
    /// Playerの操作を止めて構えと溜めの構図を与え、膝つき完了時に固定したボス正面の踏み切り位置へ滑らせる。妖精の束も現在の属性で用意する。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginStrike(OrcBossController owner) {

        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        _step = PhaseBreakStep.Ready;
        _elapsed = 0.0f;
        _hop = null;
        owner.ActionPrompt = null;
        owner.Player.SetControlLocked(true);
        owner.Player.ExternallyInvulnerable = true;
        owner.Player.SetCinematicPose(true);
        owner.Player.SetExpressionOverride(settings.CrouchExpression);
        owner.Player.PlayPose(settings.ReadyClip);
        _approach.Begin(owner);
        _shot = new PhaseBreakCameraShot(owner, settings);
        owner.CameraRig?.SetDirector(_shot);
        // 溜めの構図はボスの体の中へ入ることがあるため、構えの間だけボスを隠す。
        SetBodyHidden(owner, settings.Camera.CrouchHideBoss == true);
        // 到着点はボスの体の内側になるため、演出の間だけ体の押し合いを止める。
        SuspendBodySeparation(owner);
        _bolts = new FairyBoltStream(owner, settings.FairyStream.EffectFor(owner.Player.Element));
        _fairyPresentation.Begin(owner.Player, settings.FairyStream.EffectFor(owner.Player.Element));

    }
    /// <summary>
    /// 構えを見せながら、Playerをボスのあごの真下へ滑らせる。構えの時間が終わったらアッパーへ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    private void TickReady(OrcBossController owner, float deltaSeconds) {

        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        _elapsed += deltaSeconds;
        _approach.Move(owner, _elapsed / settings.ApproachSeconds);
        if (_elapsed >= settings.ReadySeconds) {

            BeginUppercut(owner);

        }

    }
    /// <summary>
    /// 構えからアッパーを始める。Clipの切替はAnimationのCrossfadeに任せ、構図を打ち上げへ切り替え、ボスの描画を戻し、右拳の光を出す。
    /// アッパーの時刻はこの時を0として数える。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginUppercut(OrcBossController owner) {

        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        _step = PhaseBreakStep.Strike;
        _elapsed = 0.0f;
        owner.Player.PlayPose(settings.PlayerClip);
        owner.Player.SetCinematicPaused(false);
        _shot?.Takeoff();
        // 打ち上げの構図へ切り替える瞬間に、ボスの描画とオーラを戻す。
        SetBodyHidden(owner, false);
        _fistGlow.Begin(owner, settings.FistGlowEffectFor(owner.Player.Element));

    }
    /// <summary>
    /// 踏み切りから着地まで跳ばせ、右拳から妖精を撃ち出し、先頭が顎へ届いた時に命中させる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数（ヒットストップ中は0）</param>
    private void TickStrike(OrcBossController owner, float deltaSeconds) {

        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        _elapsed += deltaSeconds;
        TickPlayer(owner, settings);
        _fistGlow.Tick(owner, deltaSeconds);

        if (_launched) {

            // 妖精の先頭が顎へ届いた瞬間に命中させる。
            float flight = _elapsed - settings.ReleaseSeconds;
            _bolts?.Fly(flight);
            if (flight >= settings.FairyStream.TravelSeconds) {

                Hit(owner, settings);

            }

        }

    }
    /// <summary>
    /// 踏み切りまでは到着点に構えたまま置き、踏み切ってから着地までは到着点の上で放物線に跳ばせる。着地後は到着点に留める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    private void TickPlayer(OrcBossController owner, OrcPhaseBreakSettings settings) {

        if (_elapsed < settings.TakeoffSeconds) {

            _approach.Place(owner, _approach.Goal);
            return;

        }

        // 着地後は位置の上書きを終え、通常の接地判定に引き継ぐ。
        if (_hop?.IsLanded == true) {

            return;

        }

        // 水平には動かさず、到着点の真上で頂点の高さまで持ち上げる。
        if (_hop is null) {

            owner.Player.PlayFootstep();

        }
        _hop ??= new ParabolicHop(_approach.Goal, _approach.Goal, settings.HopHeight, settings.LandSeconds - settings.TakeoffSeconds,
            apexProgress: (settings.ApexSeconds - settings.TakeoffSeconds) / (settings.LandSeconds - settings.TakeoffSeconds));
        _hop.Advance(_elapsed - settings.TakeoffSeconds - _hop.Elapsed);
        _approach.Place(owner, _hop.Foot);
        if (_hop.IsLanded) {

            owner.Player.PlayFootstep();

        }

    }
    /// <summary>
    /// 右拳の位置から顎へ向けて妖精の束を撃ち出し、同じFrameで構図を寄りへ切り替える。放出の瞬間は拳の姿勢を一瞬止め、放出の表情へ変える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    private void Launch(OrcBossController owner, OrcPhaseBreakSettings settings) {

        OrcPhaseBreakFairySettings fairy = settings.FairyStream;
        _launched = true;
        owner.Player.StartHitStop(settings.ReleasePoseHoldSeconds);
        owner.Player.SetExpressionOverride(settings.ReleaseExpression);
        Vector3 fist = PhaseBreakPoints.RightHand(owner);
        Vector3 chin = PhaseBreakPoints.Chin(owner, settings);
        Vector3 side = GameMath.RightOf(GameMath.FlatDirection(owner.Target.Forward, 1.0e-4f, Vector3.UnitZ));
        _bolts?.Launch(fist, chin, side, new FairyBoltShape(fairy.Count, fairy.Spread, fairy.LaunchWindow,
            fairy.TravelSeconds, fairy.Scale));

    }
    /// <summary>
    /// 命中の演出、閃光、ヒットストップ、揺れを出し、ボスを大きくのけぞらせる。後続の妖精は飛行を続ける。
    /// 時間の遅れと離れる動きは、ヒットストップが終わってからRecoilで始める。敵の蓄積・拘束は次の区間へ持ち越さないよう消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    private void Hit(OrcBossController owner, OrcPhaseBreakSettings settings) {

        Vector3 chin = PhaseBreakPoints.Chin(owner, settings);
        owner.Player.Sounds?.Play("uppercut_hit", chin);
        owner.Sounds?.Play("damage", chin);
        _step = PhaseBreakStep.Recoil;
        _recoilPlayed = false;
        _impactSlowStarted = false;
        _knockElapsed = 0.0f;
        SpawnImpactEffects(owner, settings, chin);
        owner.ScreenEffects?.Play(settings.ImpactScreenEffect);
        owner.StartHitStop(settings.HitStopSeconds);
        owner.Player.StartHitStop(settings.HitStopSeconds);
        _shot?.Impact();
        _fistGlow.EndAfter(settings.FistGlowAfterHitSeconds);
        owner.Defense.Reset();
        owner.Player.ClearEncounterEffects();
        owner.Debuffs.Clear();
        owner.Motor.ClearPositionHolds();
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.ClashLose));

    }
    /// <summary>
    /// 命中の瞬間に、あごへ共通のParticleと、Playerの属性色の命中Particleを出す。
    /// 区切りの演出の命中はすべてParticleで出し、Effekseerは使わない。枠と事前読込はEffectSpawnerに従う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    /// <param name="chin">命中するあごの位置</param>
    private static void SpawnImpactEffects(OrcBossController owner, OrcPhaseBreakSettings settings, Vector3 chin) {

        EffectSpawner? spawner = owner.Scene.GetComponents<EffectSpawner>().FirstOrDefault();
        foreach (OrcPhaseBreakEffectSettings effect in settings.ImpactEffects) {

            spawner?.Spawn(effect.Effect, chin, scale: effect.Scale, owner: owner);

        }

        OrcPhaseBreakEffectSettings element = settings.ImpactElementEffectFor(owner.Player.Element);
        spawner?.Spawn(element.Effect, chin, scale: element.Scale, owner: owner);

    }
    /// <summary>
    /// ヒットストップが終わって最初に行動時間が進んだFrameで時間の遅れを始め、その実時間の間だけボスをPlayerから離れる向きへ滑らせる。
    /// 遅れの対象からPlayerは除き、離れる動きは遅れと同じ実時間で進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    /// <param name="deltaSeconds">ヒットストップを除いた行動時間</param>
    private void TickImpactSlow(OrcBossController owner, OrcPhaseBreakSettings settings, float deltaSeconds) {

        if (!_impactSlowStarted) {

            // ヒットストップ中は行動時間が0なので、進み始めたFrameを遅れの開始とする。
            if (deltaSeconds <= 0.0f) {

                return;

            }

            _impactSlowStarted = true;
            owner.World?.Slow(layer: BossTimeLayers.PhaseBreakImpact, scale: settings.ImpactSlowScale,
                holdSeconds: settings.ImpactSlowSeconds, easeSeconds: 0.0f, exemptGroups: settings.ImpactSlowExemptGroups);
            _knockStart = owner.Position;
            _knockDirection = GameMath.FlatDirection(owner.Position - owner.Target.Position, 1.0e-4f, Vector3.UnitZ);

        }

        if (_knockElapsed >= settings.ImpactSlowSeconds) {

            return;

        }

        // 離れる動きは、時間の遅れと同じ実時間で進める。
        _knockElapsed = MathF.Min(_knockElapsed + owner.RealDelta, settings.ImpactSlowSeconds);
        float eased = GameMath.SmoothStep(_knockElapsed / settings.ImpactSlowSeconds);
        Vector3 foot = ClashGeometry.ClampToArena(owner, _knockStart + _knockDirection * settings.KnockbackDistance * eased);
        owner.Motor.Teleport(foot + Vector3.UnitY * owner.FootOffset);

    }
    /// <summary>
    /// 演出の間だけ止めたBody Separationを、Playerとボスそれぞれへ元の値のまま戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void RestoreBodySeparation(OrcBossController owner) {

        if (_savedSeparation is not { } saved) {

            return;

        }

        owner.Target.BodySeparationEnabled = saved.Player;
        owner.BodySeparationEnabled = saved.Boss;
        _savedSeparation = null;

    }
    /// <summary>
    /// 到着点はボスの体の内側になるため、PlayerとボスのBody Separationを止め、元の値を覚えておく。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void SuspendBodySeparation(OrcBossController owner) {

        _savedSeparation = (owner.Target.BodySeparationEnabled, owner.BodySeparationEnabled);
        owner.Target.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;

    }
    /// <summary>
    /// のけぞりを再生し、Playerの復帰と後続の到達、またはTimeline終了を待つ。短い間を置いて次の区切りへ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    private void TickRecoil(OrcBossController owner, float deltaSeconds) {

        // 妖精が先に命中しても、Playerは同じ時計で回転・落下・着地を続ける。
        _elapsed += deltaSeconds;
        OrcPhaseBreakSettings settings = owner.Encounter.PhaseBreak;
        TickPlayer(owner, settings);
        TickImpactSlow(owner, settings, deltaSeconds);
        _fistGlow.Tick(owner, deltaSeconds);
        if (_bolts is not null) {

            float flight = _elapsed - settings.ReleaseSeconds;
            _bolts.Fly(flight);
            if (flight >= settings.FairyStream.LaunchWindow + settings.FairyStream.TravelSeconds + settings.FairyStream.TrailSeconds) {

                _bolts.Dispose();
                _bolts = null;

            }

        }
        if (!_recoilPlayed) {

            // Playerの復帰と妖精の後続を見届けたら、ボスの戻り待ちだけで間を延ばさない。
            bool timelineFinished = owner.Timeline.Tick(deltaSeconds);
            _recoilPlayed = timelineFinished || (owner.Player.IsPoseFinished && _bolts is null);
            return;

        }

        _recoilRemaining -= deltaSeconds;
        if (_recoilRemaining <= 0.0f) {

            Finish(owner);

        }

    }
    /// <summary>
    /// 区切りを1つ進め、次の初手を跳躍に固定してから、覚醒の演出（強化のある形態）か待機へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void Finish(OrcBossController owner) {

        owner.StageIndex++;
        owner.Player.SetExpressionOverride(null);
        // 両ボーダーとも次の初手だけは跳躍に固定し、速い段階で突進を突然引かないようにする。
        owner.IdleState.PrepareOpening(owner.Profile.GetAttack(owner.Profile.Selection.LeapAttack));
        if (owner.Phase.Empower is not null) {

            owner.ChangeState(_empower);
            return;

        }

        owner.NextRecovery = owner.Phase.RecoverySeconds;
        owner.ChangeState(owner.IdleState);

    }
    /// <summary>
    /// 膝つき後の演出の進行段階。
    /// </summary>
    private enum PhaseBreakStep {

        /// <summary>
        /// 膝をついて崩れる。
        /// </summary>
        Kneel,
        /// <summary>
        /// 膝をついたまま、Playerの攻撃ボタンを待つ。
        /// </summary>
        Prompt,
        /// <summary>
        /// 構えを見せながら、ボスのあごの真下へ滑る。
        /// </summary>
        Ready,
        /// <summary>
        /// 構えからアッパーで踏み切り、妖精の束を撃ち込むまで。
        /// </summary>
        Strike,
        /// <summary>
        /// のけぞりと、覚醒へ渡すまでの待ち。
        /// </summary>
        Recoil

    }

}
