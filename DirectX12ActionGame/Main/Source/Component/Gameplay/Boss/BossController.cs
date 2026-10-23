using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 正式ボス。CharacterとStateMachine、Action Timeline、CombatRegistryなど第33回の基盤の上で動く。
/// このクラスは部品の組み立てと、被弾・状態・各部品への委譲だけを担う。
/// 行動は状態（Intro / Idle / Attack / HitReact / Break / Qte / Dead）と攻撃（BossAttack）が担当し、
/// 表示・入力・演出の寿命は個別の部品（BossBodyAnchor、BossAnimationPause、BossAuraPresenter、BossEffects など）が持つ。
/// </summary>
[SceneComponent("BossController")]
public sealed class BossController : Character {

    /// <summary>
    /// 攻撃対象のPlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// 演出カメラとCameraイベントの送り先になるCamera RigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? cameraRig = null;
    /// <summary>
    /// Effekseerの送り先になるGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;

    /// <summary>
    /// 読み込み済みのProfileを保持する。
    /// </summary>
    private BossProfile _profile = new();
    /// <summary>
    /// 開始状態へ入る前かを保持する。Modelの準備と事前読み込みが終わってから入る。
    /// </summary>
    private bool _needsInitialState = true;
    /// <summary>
    /// 登場演出を一度でも再生したかを保持する。
    /// </summary>
    private bool _introPlayed;
    /// <summary>
    /// Start時に解決した必須の部品（ターゲット・Animation・Timeline・被弾補正など）をまとめて保持する。
    /// </summary>
    private BossBound? _bound;
    /// <summary>
    /// 攻撃後の隙の間にボスを光らせる表示を保持する。
    /// </summary>
    private BossOpeningIndicator? _opening;
    /// <summary>
    /// 読み込み中の退避に使うAssetPreloaderを保持する。最初の1回だけ探して保持する。
    /// </summary>
    private AssetPreloader? _preloader;
    /// <summary>
    /// AssetPreloaderを探し終えたかを保持する。
    /// </summary>
    private bool _preloaderResolved;
    /// <summary>
    /// 胴体の中心と狙いの骨の位置を扱う部品を保持する。
    /// </summary>
    private BossBodyAnchor? _bodyAnchor;
    /// <summary>
    /// Hit Stopと溜めによるアニメーションの停止を扱う部品を保持する。
    /// </summary>
    private BossAnimationPause? _animationPause;
    /// <summary>
    /// 怒りのオーラの表示を扱う部品を保持する。
    /// </summary>
    private BossAuraPresenter? _aura;

    /// <summary>
    /// ロックオンやカメラが狙うWorld位置を取得する。胸の骨に追従し、Modelが準備できるまでは足元からの高さで代用する。
    /// </summary>
    public override Vector3 AimPoint {

        get {

            if (_bodyAnchor is not null && _bodyAnchor.TryGetAimPoint(out Vector3 point)) {

                return point;

            }

            return base.AimPoint;

        }

    }
    /// <summary>
    /// 現在のStateのHUD表示名を取得する。
    /// </summary>
    public override string StateName => _bound?.StateMachine.Current?.DisplayName ?? "Idle";

    /// <summary>
    /// 死亡中、演出で無敵にしている間、またはTimelineの無敵窓の中は無敵。
    /// </summary>
    protected override bool IsInvulnerable => !IsAlive || ScriptedInvulnerable || Timeline.IsInvincible;

    /// <summary>
    /// このFrameの実時間の秒数を取得する。時間倍率や減速の影響を受けないせめぎあいの時間計測に使う。
    /// </summary>
    internal float RealDelta { get; private set; }
    /// <summary>
    /// 攻撃対象のCharacterを取得する。
    /// </summary>
    internal Character Target => Bound.Target;
    /// <summary>
    /// 攻撃対象のPlayerを取得する。
    /// </summary>
    internal PlayerController Player => Bound.Player;
    /// <summary>
    /// 読み込み済みのProfileを取得する。
    /// </summary>
    internal BossProfile Profile => _profile;
    /// <summary>
    /// HPの段階（区切りの値・最後の段階かどうか・上限）の計算を取得する。
    /// </summary>
    internal BossHealthStages Stages => Bound.Stages;
    /// <summary>
    /// 連打のせめぎあいで負けた回数を取得する。再戦で0へ戻す。
    /// </summary>
    internal ClashFailureTally ClashFailures => Bound.ClashFailures;
    /// <summary>
    /// Assetの取得口を取得する。
    /// </summary>
    internal AssetManager AssetManager => Assets;
    /// <summary>
    /// Animation再生部品を取得する。
    /// </summary>
    internal PlayerAnimator Animator => Bound.Animator;
    /// <summary>
    /// Timeline再生部品を取得する。
    /// </summary>
    internal BossTimelineRunner Timeline => Bound.Timeline;
    /// <summary>
    /// Timelineイベントの送り先をまとめた部品を取得する。
    /// </summary>
    internal TimelineEventDispatcher Dispatcher => Bound.Dispatcher;
    /// <summary>
    /// Effekseerの再生・停止・移動の窓口を取得する。
    /// </summary>
    internal BossEffects Effects => Bound.Effects;
    /// <summary>
    /// 攻撃判定の管理を取得する。
    /// </summary>
    internal BossStrikeTracker Strikes => Bound.Strikes;
    /// <summary>
    /// 予兆と判定が共有する位置・向きの管理を取得する。
    /// </summary>
    internal BossAreaTracker Areas => Bound.Areas;
    /// <summary>
    /// 怯みとBreakの管理を取得する。
    /// </summary>
    internal BossDefense Defense => Bound.Defense;
    /// <summary>
    /// 攻撃の選択を取得する。
    /// </summary>
    internal BossActionSelector Selector => Bound.Selector;
    /// <summary>
    /// HUDへ渡す表示用の状態を組み立てる部品を取得する。
    /// </summary>
    internal BossStatusPresenter StatusPresenter => Bound.StatusPresenter;
    /// <summary>
    /// せめぎあいのボタンを読む部品を取得する。
    /// </summary>
    internal BossInputReader ClashInputReader => Bound.ClashInputReader;
    /// <summary>
    /// Camera Rigを取得する。
    /// </summary>
    internal PlayerCameraRig? CameraRig { get; private set; }
    /// <summary>
    /// 時間倍率の窓口を取得する。
    /// </summary>
    internal WorldTime? World { get; private set; }
    /// <summary>
    /// 現在のHPの段階（0から始まる）を取得または設定する。せめぎあいに成功するたびに1つ進む。
    /// </summary>
    internal int StageIndex { get; set; }
    /// <summary>
    /// 現在の段階の設定を取得する。
    /// </summary>
    internal BossPhaseSettings Phase => _profile.Phases[StageIndex];
    /// <summary>
    /// 演出などで被弾を受け付けないかを取得または設定する。
    /// </summary>
    internal bool ScriptedInvulnerable { get; set; }
    /// <summary>
    /// 重力と接地吸着を止めるかを取得または設定する。放物線で位置を決める間にtrueにする。
    /// </summary>
    internal bool SuspendGravity { get; set; }
    /// <summary>
    /// 次の待機で動かず構える秒数を取得または設定する。
    /// </summary>
    internal float NextRecovery { get; set; }
    /// <summary>
    /// ボス名の大きな表示を続ける残り秒数を取得または設定する。
    /// </summary>
    internal float BannerRemaining { get; set; }
    /// <summary>
    /// せめぎあい中の押し合いの状態を取得または設定する。せめぎあい中でなければnull。
    /// </summary>
    internal ClashModel? Clash { get; set; }
    /// <summary>
    /// 演出中の時間制限のない単発操作の案内を取得または設定する。
    /// </summary>
    internal BossActionPrompt? ActionPrompt { get; set; }
    /// <summary>
    /// バリアを張っているかを取得または設定する。HUDのゲージの色に使う。
    /// </summary>
    internal bool BarrierActive { get; set; }
    /// <summary>
    /// 登場演出の着地点（足元）を取得する。読み込み中にボスを場外へ退避させた場合だけ値があり、登場演出がここへ降りる。
    /// </summary>
    internal Vector3? IntroLandingFoot { get; private set; }
    /// <summary>
    /// 登場の状態を取得する。
    /// </summary>
    internal BossIntroState IntroState { get; } = new();
    /// <summary>
    /// 待機と接近の状態を取得する。
    /// </summary>
    internal BossIdleState IdleState { get; } = new();
    /// <summary>
    /// 攻撃の状態を取得する。
    /// </summary>
    internal BossAttackState AttackState { get; } = new();
    /// <summary>
    /// 小さな怯みの状態を取得する。
    /// </summary>
    internal BossHitReactState HitReactState { get; } = new();
    /// <summary>
    /// Breakの状態を取得する。
    /// </summary>
    internal BossBreakState BreakState { get; } = new();
    /// <summary>
    /// せめぎあいの状態（最後のHPを削り切った時の連打）を取得する。
    /// </summary>
    internal BossQteState QteState { get; } = new();
    /// <summary>
    /// HPの区切りで入る膝つき・決めの一撃・のけぞりの状態を取得する。
    /// </summary>
    internal BossPhaseBreakState PhaseBreakState { get; } = new();
    /// <summary>
    /// 強化カットインの状態を取得する。
    /// </summary>
    internal BossEmpowerState EmpowerState { get; } = new();
    /// <summary>
    /// 撃破の状態を取得する。
    /// </summary>
    internal BossFinisherState FinisherState { get; } = new();
    /// <summary>
    /// 描画先のClient領域の大きさ（Pixel）を取得する。
    /// </summary>
    internal (uint Width, uint Height) ClientSize => Core.GetClientSize();
    /// <summary>
    /// UIの基準解像度を管理する盤面を取得する。
    /// </summary>
    internal UIBoard Board => UIBoard;
    /// <summary>
    /// 演出の画角合わせに使う現在の画面比を取得する。
    /// </summary>
    internal float ViewAspect {

        get {

            (uint width, uint height) = ClientSize;
            return (float)width / Math.Max(1u, height);

        }

    }
    /// <summary>
    /// Playerとの水平距離を取得する。
    /// </summary>
    internal float DistanceToTarget {

        get {

            Vector3 toTarget = GameMath.Flat(Target.Position - Position);
            return toTarget.Length();

        }

    }
    /// <summary>
    /// 準備中・操作停止中・決着中のシネマティック表示を取得する。
    /// </summary>
    internal bool Cinematic => _needsInitialState || Player.ControlLocked || !Player.IsAlive || !IsAlive;
    /// <summary>
    /// せめぎあいの火花がある間だけ、照明用の接点を取得する。現在の状態が接点を持つ時だけ値がある。
    /// </summary>
    internal Vector3? ClashContact => CurrentState?.LightContact(this);

    /// <summary>
    /// 現在の状態を、被弾・オーラ・接点の問い合わせに答えられる形で取得する。
    /// </summary>
    private IBossState? CurrentState => _bound?.StateMachine.Current as IBossState;
    /// <summary>
    /// 現在の状態のオーラの扱いを取得する。状態が無ければ通常の追従。
    /// </summary>
    private BossAuraMode CurrentAuraMode => CurrentState?.AuraMode ?? BossAuraMode.Follow;
    /// <summary>
    /// Start時に固定した必須の部品を取得する。Start前に触れた場合は原因の分かる例外にする。
    /// </summary>
    private BossBound Bound => _bound ?? throw new InvalidOperationException("BossController is not started.");

    /// <summary>
    /// 参照・Timeline・部品を解決する。開始状態へはModelの準備が終わってから入る。
    /// </summary>
    public override void Start() {

        base.Start();
        if (target is null) {

            throw new InvalidDataException("BossController.target must reference the Player GameObject.");

        }

        Character targetCharacter = target.RequireComponent<Character>("BossController.target must have a Character.");
        PlayerController player = target.RequireComponent<PlayerController>("BossController.target must have a PlayerController.");
        RiggedModelRenderer renderer = GameObject.RequireComponent<RiggedModelRenderer>("BossController requires a RiggedModelRenderer on the same GameObject.");
        PlayerAnimator animator = new PlayerAnimator(renderer, _profile.Model.IdleClip, _profile.Model.CrossfadeSeconds);
        CameraRig = cameraRig?.GetComponent<PlayerCameraRig>();
        World = Scene.GetComponents<WorldTime>().FirstOrDefault();
        BossEffects bossEffects = new BossEffects(effects?.GetComponent<EffekseerSpawner>(), this);
        BossHealthStages stages = new BossHealthStages(_profile.Phases.Count, _profile.Qte.FinalHealth, Health);
        ClashFailureTally clashFailures = new();
        // ボス専用のTimelineイベントを、Timelineを読む前に登録表へ加える。
        BossTimelineEvents.EnsureRegistered();
        BossTimelineRunner timeline = new BossTimelineRunner(this);
        BossAreaTracker areas = new BossAreaTracker(this);
        BossStrikeTracker strikes = new BossStrikeTracker(this);
        BossDefense defense = new BossDefense(_profile.Defense);
        BossDamageRuleSet damageRules = new BossDamageRuleSet([new BreakStateDamageRule(), new OpeningDamageRule(), new CloseRangeBreakRule(), new AirborneHitRule(), new AttackBreakRule()]);
        _opening = new BossOpeningIndicator(renderer, _profile.Pressure.OpeningTint);
        BossActionSelector selector = new BossActionSelector(_profile, new Random());
        _bodyAnchor = new BossBodyAnchor(renderer, _profile.Model, GameObject, Motor);
        _animationPause = new BossAnimationPause(animator);
        _aura = new BossAuraPresenter(bossEffects);
        BossStatusPresenter statusPresenter = new BossStatusPresenter(this);
        // 攻撃・演出のイベントが使うサービスを登録する。
        TimelineEventServices services = new() {

            Camera = CameraRig,
            Effekseer = bossEffects.Spawner,
            Screens = Scene.GetComponents<ScreenEffectController>().FirstOrDefault(),
            Strikes = strikes

        };
        TimelineEventDispatcher dispatcher = new TimelineEventDispatcher(this, services);
        StateMachine<BossController> stateMachine = new StateMachine<BossController>(this);
        InputActionMap map = Input.GetActionMap("Player");
        BossInputReader clashInputReader = new BossInputReader(map.GetAction("Attack"), map.GetAction("HeavyAttack"), Core, Input);
        InputActionMap system = Input.GetActionMap("System");
        BossAreaDebugToggle areaDebug = new BossAreaDebugToggle(areas, system.GetAction("HideBossAreas"), system.GetAction("ShowAllBossAreas"));
        // 生成が終わった部品を、以後の参照用に1回でまとめて固定する。
        _bound = new BossBound {

            Target = targetCharacter,
            Player = player,
            Stages = stages,
            Renderer = renderer,
            Animator = animator,
            Timeline = timeline,
            Dispatcher = dispatcher,
            Effects = bossEffects,
            Strikes = strikes,
            Areas = areas,
            Defense = defense,
            Selector = selector,
            StatusPresenter = statusPresenter,
            ClashInputReader = clashInputReader,
            AreaDebug = areaDebug,
            DamageRules = damageRules,
            StateMachine = stateMachine,
            ClashFailures = clashFailures

        };

    }
    /// <summary>
    /// 状態・攻撃判定・怯みの管理を、このボスの時間倍率で進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        RealDelta = deltaSeconds;
        if (_bound is not { } bound) {

            return;

        }

        bound.AreaDebug.Update();
        if (!Animator.IsReady) {

            return;

        }

        if (HoldOffStageWhileLoading()) {

            return;

        }

        if (_needsInitialState) {

            _needsInitialState = false;
            EnterInitialState();

        }

        // 行動はこのボスの時間倍率に従う。WorldTimeがenemy Groupを遅くすると、状態・Timeline・重力・Animationがそろって遅くなる。
        Animator.TimeScale = TimeScale;
        float actionDelta = ConsumeHitStop(deltaSeconds * TimeScale);
        BannerRemaining = Math.Max(0.0f, BannerRemaining - deltaSeconds);
        if (Target.IsRuntimeReady && IsAlive) {

            Vector3 toTarget = GameMath.Flat(Target.Position - Position);
            float distance = toTarget.Length();
            float angle = distance > 0.01f ? GameMath.RadiansToDegrees(MathF.Acos(Math.Clamp(Vector3.Dot(Forward, toTarget / distance), -1.0f, 1.0f))) : 0.0f;
            Selector.Observe(actionDelta, distance, angle);

        }

        bound.StateMachine.Tick(actionDelta);
        Strikes.Tick(actionDelta * Timeline.Speed);
        if (!SuspendGravity) {

            Motor.StepVertical(actionDelta);

        }

        Defense.Update(actionDelta, Target.IsRuntimeReady ? DistanceToTarget : 0.0f, _profile.Pressure);
        _animationPause?.Refresh(Timeline.IsHolding && IsAlive);
        _opening?.Update((Timeline.IsOpening || Timeline.IsHolding) && IsAlive);
        UpdateAura();
        _bodyAnchor?.Update();

    }
    /// <summary>
    /// Native Animationの更新後に、現在の状態が持つ接点や表示の同期を行う。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        base.LateUpdate(deltaSeconds);
        CurrentState?.LateSync(this);

    }
    /// <summary>
    /// 状態を終了し、Effectを止めてから破棄する。
    /// </summary>
    public override void OnDestroy() {

        _bound?.StateMachine.Stop();
        _aura?.Stop();
        Timeline?.Stop();
        Strikes?.Clear();
        base.OnDestroy();

    }

    /// <summary>
    /// 無効化時に判定・予兆・専用演出を解除し、再有効化では通常の状態へ入り直す。
    /// </summary>
    /// <param name="active">更新対象として有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _bound?.StateMachine.Stop();
            Timeline?.Stop();
            Strikes?.Clear();
            _aura?.Stop();
            _needsInitialState = true;

        }

    }
    /// <summary>
    /// 被弾を受けた後に、HPの区切り、Break、怯みの順で反応を決める。
    /// HPが区切りに達したらそれ以上は減らさず、最後の区切りはせめぎあい、それ以外は膝つきの演出へ移る。
    /// </summary>
    /// <param name="damage">受けた被弾の情報</param>
    protected override void OnDamaged(DamageInfo damage) {

        // HPが0まで削られても、区切りの確認でHPを戻すため、生死では分岐しない。
        // Break中・攻撃後の隙・空中からの命中は、補正ルールの倍率で追加のダメージを受ける。
        BossHitModifier modifier = Bound.DamageRules.Resolve(this, damage);
        float extra = damage.Damage * (modifier.Damage - 1.0f);
        if (extra > 0.0f) {

            Health.ApplyDamage(extra);

        }

        float boundary = Stages.Boundary(StageIndex);
        if (Health.Current <= boundary) {

            Health.Set(boundary);
            // Playerが倒れている時は、区切りでもせめぎあいを始めず、敗北の演出を優先する。
            if (Target.IsAlive) {

                if (Stages.IsFinal(StageIndex)) {

                    ChangeState(QteState);

                }
                else {

                    ChangeState(PhaseBreakState);

                }

            }

            return;

        }

        BossDamageOutcome outcome = Defense.Receive(damage.Damage, Timeline.IsTelegraphing, modifier.Break);
        // 被弾の反応を受けるかは状態自身が答える。Break・怯みの判断も状態の答えだけで決める。
        IBossState? state = CurrentState;
        if (outcome == BossDamageOutcome.None || state is null || !state.ReactsToDamage) {

            return;

        }

        if (outcome == BossDamageOutcome.Break) {

            // 空中や、スーパーアーマーの時間窓にある攻撃は被弾で中断しない。ただしBreakは中断する。
            if (state.AcceptsBreak) {

                ChangeState(BreakState);

            }

            return;

        }

        if (!state.PreventsFlinch) {

            ChangeState(HitReactState);

        }

    }
    /// <summary>
    /// Hit Stopの開始と終了に合わせてAnimationを止める、または再開する。
    /// </summary>
    /// <param name="stopped">Hit Stopで止めるか</param>
    protected override void OnHitStopChanged(bool stopped) => _animationPause?.SetHitStop(stopped, Timeline.IsHolding);
    /// <summary>
    /// Profile JSONを読み、共通の調整値を返す。足元までの距離はModelの接地基準にSceneの拡大率を掛けて求める。
    /// </summary>
    /// <param name="profilePath">読み込むCharacter ProfileのAsset Path</param>
    /// <returns>共通の調整値</returns>
    protected override CharacterSettings LoadSettings(string profilePath) {

        _profile = BossProfile.Load(Assets, profilePath);
        _profile.Character.FootOffset = -_profile.Model.FootLocalY * GameObject.Transform.Scale[1];
        return _profile.Character;

    }
    /// <summary>
    /// 再戦のために全ての状態と見た目を最初に戻す。
    /// </summary>
    protected override void OnReset() {

        _bound?.StateMachine.Stop();
        _bound?.ClashFailures.Reset();
        Timeline?.Stop();
        Strikes?.Clear();
        Defense?.Reset();
        _opening?.Update(false);
        _animationPause?.Reset();
        Selector?.Reset();
        World?.Release(BossTimeLayers.Timing);
        Effects?.StopAll();
        _aura?.Forget();
        StageIndex = 0;
        IdleState.PrepareOpening(null);
        ScriptedInvulnerable = false;
        SuspendGravity = false;
        BarrierActive = false;
        Clash = null;
        BannerRemaining = 0.0f;
        NextRecovery = 0.0f;
        StatusPresenter?.Reset();
        Animator?.Reset();
        _needsInitialState = true;

    }

    /// <summary>
    /// 次の状態へ切り替える。
    /// </summary>
    /// <param name="next">遷移先の状態</param>
    internal void ChangeState(IState<BossController> next) => Bound.StateMachine.Change(next);
    /// <summary>
    /// 床予兆の所有者へ投影表示を生成する。
    /// </summary>
    /// <param name="material">ロード中に準備した共有Material</param>
    /// <returns>呼出し元が解除する表示</returns>
    internal Decal CreateAreaDecal(Material material) => new(Core, material);
    /// <summary>
    /// 演出が所有して終了時に解放するNative Particleを作る。
    /// </summary>
    /// <param name="path">Particle JSONのPath</param>
    /// <param name="position">発生位置</param>
    /// <returns>呼出元が所有するParticle</returns>
    internal NativeParticleEffect CreateCinematicParticle(string path, Vector3 position) => Core.PlayParticleEffect(path, position);
    /// <summary>
    /// ストライクのDamage表から基準Damageを取得する。
    /// </summary>
    /// <param name="key">Damage表のキー</param>
    /// <returns>基準Damage</returns>
    internal float ResolveStrikeDamage(string key) => _profile.Damage[key];
    /// <summary>
    /// 攻撃がPlayerに当たったことを行動の選択へ伝える。
    /// </summary>
    /// <param name="victim">攻撃を受けた相手</param>
    internal void OnStrikeLanded(Character victim) {

        Selector.NotifyHit();
        // 重い一撃が当たった手応えとして、相手の体に命中のEffectを出す。揺れと止まりはstrikeのfinalEventsとhitStopが担当する。
        Effects.Spawn(_profile.Effects.HitHeavy, victim.AimPoint, scale: _profile.Effects.HitHeavyScale);

    }
    /// <summary>
    /// ボスのModelの描画だけを出す・消す。Animation・判定・Effectの更新は止めない。
    /// </summary>
    /// <param name="rendering">描画するならtrue、消すならfalse</param>
    internal void SetBodyRendering(bool rendering) => Bound.Renderer.Enabled = rendering;
    /// <summary>
    /// 演出カメラを解除し、通常の追従をPlayerの背後からボスを見る向きへ合わせる。
    /// </summary>
    internal void ReleaseCameraDirector() {

        CameraRig?.SetDirector(null);
        CameraRig?.AlignBehindPlayerTowards(Position);

    }
    /// <summary>
    /// Playerの方へ向き直る。
    /// </summary>
    /// <param name="maximumDegrees">今回回せる最大角度</param>
    internal void FaceTarget(float maximumDegrees) => Motor.Face(Target.Position - Position, maximumDegrees);
    /// <summary>
    /// 現在の状態とHPの段階に合わせてオーラを更新する。せめぎあい中は既存の再生を保つ。
    /// </summary>
    internal void UpdateAura() => _aura?.Refresh(IsAlive, CurrentAuraMode, Phase.Empower, Position);

    /// <summary>
    /// 読み込み中は、登場演出の着地点で待機姿勢のボスが見えないよう場外へ退避させ、読み込みが終わるまでtrueを返す。
    /// 退避は読み込み中だけ行い、着地点は登場演出が使う。AssetPreloaderは最初の1回だけ探して保持する。
    /// </summary>
    /// <returns>読み込み中でUpdateを止めるならtrue</returns>
    private bool HoldOffStageWhileLoading() {

        if (!_preloaderResolved) {

            _preloader = Scene.GetComponents<AssetPreloader>().FirstOrDefault();
            _preloaderResolved = true;

        }

        if (_preloader is null || _preloader.IsLoaded) {

            return false;

        }

        if (IntroLandingFoot is null && _profile.Intro.PlayOnStart && !_introPlayed) {

            IntroLandingFoot = Position;
            SuspendGravity = true;
            Motor.Teleport(Position + Vector3.UnitY * 300.0f + Vector3.UnitY * FootOffset);

        }

        return true;

    }
    /// <summary>
    /// 開始時または再戦後の最初の状態へ入る。
    /// </summary>
    private void EnterInitialState() {

        bool intro = _profile.Intro.PlayOnStart && !_introPlayed || _profile.Intro.PlayOnRestart && _introPlayed;
        _introPlayed = true;
        if (intro) {

            ChangeState(IntroState);
            return;

        }

        StatusPresenter.ShowHud();
        NextRecovery = Phase.RecoverySeconds;
        ChangeState(IdleState);

    }

    /// <summary>
    /// Start時に生成して固定する必須の部品をまとめる。
    /// </summary>
    private sealed class BossBound {

        /// <summary>
        /// 攻撃対象のCharacterを取得する。
        /// </summary>
        internal required Character Target { get; init; }
        /// <summary>
        /// 攻撃対象のPlayerを取得する。
        /// </summary>
        internal required PlayerController Player { get; init; }
        /// <summary>
        /// HPの段階の計算を取得する。
        /// </summary>
        internal required BossHealthStages Stages { get; init; }
        /// <summary>
        /// ボスのModelの描画部品を取得する。描画の出し入れだけに使う。
        /// </summary>
        internal required RiggedModelRenderer Renderer { get; init; }
        /// <summary>
        /// Animation再生部品を取得する。
        /// </summary>
        internal required PlayerAnimator Animator { get; init; }
        /// <summary>
        /// Timeline再生部品を取得する。
        /// </summary>
        internal required BossTimelineRunner Timeline { get; init; }
        /// <summary>
        /// Timelineイベントの送り先をまとめた部品を取得する。
        /// </summary>
        internal required TimelineEventDispatcher Dispatcher { get; init; }
        /// <summary>
        /// Effekseerの再生・停止・移動の窓口を取得する。
        /// </summary>
        internal required BossEffects Effects { get; init; }
        /// <summary>
        /// 攻撃判定の管理を取得する。
        /// </summary>
        internal required BossStrikeTracker Strikes { get; init; }
        /// <summary>
        /// 予兆と判定が共有する位置・向きの管理を取得する。
        /// </summary>
        internal required BossAreaTracker Areas { get; init; }
        /// <summary>
        /// 怯みとBreakの管理を取得する。
        /// </summary>
        internal required BossDefense Defense { get; init; }
        /// <summary>
        /// 攻撃の選択を取得する。
        /// </summary>
        internal required BossActionSelector Selector { get; init; }
        /// <summary>
        /// HUDへ渡す表示用の状態を組み立てる部品を取得する。
        /// </summary>
        internal required BossStatusPresenter StatusPresenter { get; init; }
        /// <summary>
        /// せめぎあいのボタンを読む部品を取得する。
        /// </summary>
        internal required BossInputReader ClashInputReader { get; init; }
        /// <summary>
        /// 範囲表示の切り替えを取得する。
        /// </summary>
        internal required BossAreaDebugToggle AreaDebug { get; init; }
        /// <summary>
        /// 被弾に掛ける補正ルールの一覧を取得する。
        /// </summary>
        internal required BossDamageRuleSet DamageRules { get; init; }
        /// <summary>
        /// 状態を切り替える部品を取得する。
        /// </summary>
        internal required StateMachine<BossController> StateMachine { get; init; }
        /// <summary>
        /// 連打のせめぎあいで負けた回数を取得する。
        /// </summary>
        internal required ClashFailureTally ClashFailures { get; init; }

    }

}
