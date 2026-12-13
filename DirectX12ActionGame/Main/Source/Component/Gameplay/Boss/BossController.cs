using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通のボス戦闘と状態を組み立てる。登場・区切り・QTE・撃破は同じObjectの演出部品へ委ねる。
/// </summary>
public abstract class BossController : Character, IEnemyHudSource {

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
    /// 飛び道具が地形（足場・柱）に当たるかを調べるRaycastのGameObjectを保持する。無ければ地形には当たらない。
    /// </summary>
    [SerializeField]
    private GameObject? projectileQuery = null;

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
    private BossBindings? _bound;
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
    /// 段階の気（オーラ）の表示を扱う部品を保持する。
    /// </summary>
    private BossAuraPresenter? _aura;
    /// <summary>
    /// 攻撃の間の動き方を保持する。開始時にCreateLocomotionで作る。
    /// </summary>
    private BossLocomotion? _locomotion;

    /// <summary>
    /// 共通HUDへ状態を渡せるかを取得する。
    /// </summary>
    bool IEnemyHudSource.IsHudReady => IsRuntimeReady;
    /// <summary>
    /// 設定から確定したHPの段階数を共通HUDへ渡す。
    /// </summary>
    int IEnemyHudSource.HealthStageCount => Stages.Count;
    /// <summary>
    /// 共通UIへ演出中の表示切り替えを渡す。
    /// </summary>
    bool IEnemyHudSource.Cinematic => Cinematic;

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
    /// このFrameの実時間の秒数を取得する。時間倍率や減速の影響を受けない演出の時間計測に使う。
    /// </summary>
    internal float RealDelta { get; private set; }
    /// <summary>
    /// 演出のスキップの受付を取得する。演出を進める状態が飛ばせる間だけ申し出る。
    /// </summary>
    internal CinematicSkip CinematicSkip => Context.CinematicSkip;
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
    /// 跳躍の着地点などに使うステージの位置を取得する。ステージを持たないボスは空の設定を返す。
    /// </summary>
    internal virtual BossStageSettings Stage { get; } = new();
    /// <summary>
    /// Assetの取得口を取得する。
    /// </summary>
    internal AssetManager AssetManager => Assets;
    /// <summary>
    /// 共通Sceneの全画面効果の再生先を取得する。
    /// </summary>
    internal ScreenEffectController? ScreenEffects => Context.ScreenEffects;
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
    /// 飛び道具の管理を取得する。
    /// </summary>
    internal BossProjectileTracker Projectiles => Bound.Projectiles;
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
    /// 攻撃の間の動き方（歩く・飛ぶ）を取得する。
    /// </summary>
    internal BossLocomotion Locomotion => _locomotion ?? throw new InvalidOperationException($"{GetType().Name}は開始されていません。");
    /// <summary>
    /// Camera Rigを取得する。
    /// </summary>
    internal PlayerCameraRig? CameraRig { get; private set; }
    /// <summary>
    /// 時間倍率の窓口を取得する。
    /// </summary>
    internal WorldTime? World { get; private set; }
    /// <summary>
    /// 現在のHPの段階（0から始まる）を取得または設定する。区切りの演出が終わるたびに1つ進む。
    /// </summary>
    internal int StageIndex { get; set; }
    /// <summary>
    /// 区切りの演出の途中から、次の段階の飾り（手の炎など）を先に出しておくかを取得または設定する。
    /// 構え直した所から段階が進んだ後の戦闘まで、飾りを途切れさせないために使う。段階が進んだら戻す。
    /// </summary>
    internal bool AdornmentsAhead { get; set; }
    /// <summary>
    /// 現在の段階の設定を取得する。
    /// </summary>
    internal BossPhaseSettings Phase => _profile.Phases[StageIndex];
    /// <summary>
    /// 演出などで被弾を受け付けないかを取得または設定する。
    /// </summary>
    internal bool ScriptedInvulnerable { get; set; }
    /// <summary>
    /// 演出の台本が武器を振っている間trueにして、武器の残像を出させる。
    /// </summary>
    internal bool ScriptedWeaponTrail { get; set; }
    /// <summary>
    /// 武器を振っている区間か取得する。攻撃のTimelineのweaponTrail区間か、演出の指定の間true。
    /// </summary>
    internal bool WeaponTrailActive => ScriptedWeaponTrail || (_bound?.Timeline.IsWeaponTrail ?? false);
    /// <summary>
    /// 重力と接地吸着を止めるかを取得または設定する。放物線で位置を決める間にtrueにする。
    /// </summary>
    internal bool SuspendGravity { get; set; }
    /// <summary>
    /// 次の待機で動かず構える秒数を取得または設定する。
    /// </summary>
    internal float NextRecovery { get; set; }
    /// <summary>
    /// 登場の称号と名前の画像（BossTitleCard）を表示するかを取得または設定する。登場の状態が咆哮で出し、終わる時に消す。
    /// </summary>
    internal bool TitleCardShown { get; set; }
    /// <summary>
    /// HUDへ出すQTEの押し合いの状態を取得または設定する。QTE中でなければnull。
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
    /// 外部から進行を制御する場合の待機状態。未設定なら通常の行動選択を使う。
    /// </summary>
    internal IBossState? IdleOverride { get; set; }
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
    /// Breakの状態を取得する。開始時にCreateBreakStateで作る（飛ぶボスは空中から墜ちる状態などへ差し替える）。
    /// </summary>
    internal IBossState BreakState { get; private set; } = new BossBreakState();
    /// <summary>
    /// 撃破演出の部品が無い時に使う共通の撃破状態を取得する。
    /// </summary>
    internal BossDefeatState DefeatState { get; } = new();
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
    internal bool Cinematic => _needsInitialState || (Player.ControlLocked && !PlayerActionLock) || !Player.IsAlive || !IsAlive;
    /// <summary>
    /// 戦闘中のプレイヤーの技（覚醒の一閃など）が操作を一時的に止めている間trueにする。演出（黒帯・HUD非表示）として扱わない。
    /// </summary>
    internal bool PlayerActionLock { get; set; }
    /// <summary>
    /// 状態の現在の段階が、記録へ含める戦闘または入力中のQTEかを取得する。
    /// </summary>
    internal bool CountsBattleTime => !_needsInitialState && CurrentState?.CountsBattleTime(this) == true;
    /// <summary>
    /// 照明に使う接点を取得する。現在の状態が接点を持つ時だけ値がある。
    /// </summary>
    internal Vector3? ClashContact => CurrentState?.LightContact(this);
    /// <summary>
    /// 現在の状態を取得する。
    /// </summary>
    internal IBossState? CurrentState => _bound?.StateMachine.Current as IBossState;

    /// <summary>
    /// 現在の状態の気の扱いを取得する。状態が無ければ通常の追従。
    /// </summary>
    private BossAuraMode CurrentAuraMode => CurrentState?.AuraMode ?? BossAuraMode.Follow;
    /// <summary>
    /// Start時に固定した必須の部品を取得する。Start前に触れた場合は原因の分かる例外にする。
    /// </summary>
    private BossBindings Bound => _bound ?? throw new InvalidOperationException($"{GetType().Name}は開始されていません。");

    /// <summary>
    /// 共通の表示組立から共通HUDの状態を取得する。
    /// </summary>
    /// <returns>現在の表示用の状態</returns>
    BossStatusSnapshot IEnemyHudSource.GetHudStatus() => StatusPresenter.CreateSnapshot();
    /// <summary>
    /// 参照・Timeline・部品を解決する。開始状態へはModelの準備が終わってから入る。
    /// </summary>
    public override void Start() {

        base.Start();
        string name = GetType().Name;
        if (target is null) {

            throw new InvalidDataException($"{name}.targetにはプレイヤーのGameObjectを指定してください。");

        }

        Character targetCharacter = target.RequireComponent<Character>($"{name}.targetにはCharacterが必要です。");
        PlayerController player = target.RequireComponent<PlayerController>($"{name}.targetにはPlayerControllerが必要です。");
        RiggedModelRenderer renderer = GameObject.RequireComponent<RiggedModelRenderer>($"{name}と同じGameObjectへRiggedModelRendererを付けてください。");
        PlayerAnimator animator = new PlayerAnimator(renderer, _profile.Model.IdleClip, _profile.Model.CrossfadeSeconds,
            _profile.Model.FinishedCrossfadeSeconds >= 0.0f ? _profile.Model.FinishedCrossfadeSeconds : null);
        CameraRig = cameraRig?.GetComponent<PlayerCameraRig>();
        World = Scene.GetComponents<WorldTime>().FirstOrDefault();
        BossEffects bossEffects = new BossEffects(effects?.GetComponent<EffekseerSpawner>(), this);
        // 最後の区切りで残すHPはQTEの部品が決める。QTEが無いボスは最後の区切りで0になり、そのまま撃破へ進む。
        float finalHealth = FindSequence<IBossQteSequence>()?.FinalHealth ?? 0.0f;
        BossHealthStages stages = new BossHealthStages(_profile.Phases.Count, finalHealth, Health);
        // ボス専用のTimelineイベントを、Timelineを読む前に登録表へ加える。
        BossTimelineEvents.EnsureRegistered();
        BossTimelineRunner timeline = new BossTimelineRunner(this);
        BossAreaTracker areas = new BossAreaTracker(this);
        BossStrikeTracker strikes = new BossStrikeTracker(this);
        BossProjectileTracker projectiles = new BossProjectileTracker(this, projectileQuery?.GetComponent<Seisei3DActionGame.Physics.Raycast>());
        BossDefense defense = new BossDefense(_profile.Defense);
        BossActionSelector selector = new(_profile, new Random(), CanSelectAttack);
        _bodyAnchor = new BossBodyAnchor(renderer, _profile.Model, GameObject, Motor);
        _animationPause = new BossAnimationPause(animator);
        _aura = new BossAuraPresenter(bossEffects);
        BossStatusPresenter statusPresenter = new BossStatusPresenter(this);
        _locomotion = CreateLocomotion();
        BreakState = CreateBreakState();
        // 攻撃・演出のイベントが使うサービスを登録する。
        TimelineEventServices services = new() {

            Camera = CameraRig,
            Effekseer = bossEffects.Spawner,
            Screens = Context.ScreenEffects,
            Strikes = strikes,
            Projectiles = projectiles

        };
        TimelineEventDispatcher dispatcher = new TimelineEventDispatcher(this, services);
        StateMachine<BossController> stateMachine = new StateMachine<BossController>(this);
        InputActionMap system = Input.GetActionMap("System");
        BossAreaDebugToggle areaDebug = new BossAreaDebugToggle(areas, system.GetAction("HideBossAreas"),
            system.GetAction("ShowAllBossAreas"));
        // 生成が終わった部品を、以後の参照用に1回でまとめて固定する。
        _bound = new BossBindings {

            Target = targetCharacter,
            Player = player,
            Stages = stages,
            Renderer = renderer,
            Animator = animator,
            Timeline = timeline,
            Dispatcher = dispatcher,
            Effects = bossEffects,
            Strikes = strikes,
            Projectiles = projectiles,
            Areas = areas,
            Defense = defense,
            Selector = selector,
            StatusPresenter = statusPresenter,
            AreaDebug = areaDebug,
            StateMachine = stateMachine

        };
        Motor.FacingSmoothSeconds = _profile.Movement.FacingSmoothSeconds;
        OnBossStarted();
        BossAttackRegistry.Prepare(this, _profile.Attacks);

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
        if (Target.IsRuntimeReady && IsAlive) {

            Vector3 toTarget = GameMath.Flat(Target.Position - Position);
            float distance = toTarget.Length();
            float angle = distance > 0.01f ? GameMath.RadiansToDegrees(MathF.Acos(Math.Clamp(Vector3.Dot(Forward,
                toTarget / distance), -1.0f, 1.0f))) : 0.0f;
            Selector.Observe(actionDelta, distance, angle);

        }

        // 動く足場に乗っているボスは、どの状態でも足場と一緒に運ぶ。
        if (IsAlive) {

            _locomotion?.Carry(this, actionDelta);

        }

        bound.StateMachine.Tick(actionDelta);
        Strikes.Tick(actionDelta * Timeline.Speed);
        Projectiles.Tick(actionDelta);
        if (!SuspendGravity) {

            Motor.StepVertical(actionDelta);

        }

        Defense.Update(actionDelta);
        _animationPause?.Refresh(Timeline.IsHolding && IsAlive);
        UpdateAura();
        Motor.UpdatePresentation(actionDelta);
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
        _bound?.Timeline.Stop();
        _bound?.Strikes.Clear();
        _bound?.Projectiles.Clear();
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
            _bound?.Timeline.Stop();
            _bound?.Strikes.Clear();
            _bound?.Projectiles.Clear();
            _aura?.Stop();
            _needsInitialState = true;

        }

    }
    /// <summary>
    /// HPを今の区切りより下へは減らさない。区切りを越える一撃でもHPが一瞬0になり、撃破と同じ解放（炎の蓄積などのデバフの消去・音の停止）が
    /// 区切りの演出より先に走るのを防ぐ。区切りの演出はOnDamagedが始める。撃破はHealth.Setで直接0にするので、この制限を受けない。
    /// </summary>
    /// <param name="damage">減らすHP</param>
    /// <returns>実際に減ったHP</returns>
    protected override float ApplyHealthDamage(float damage) {

        float boundary = Stages.Boundary(StageIndex);
        return base.ApplyHealthDamage(boundary > 0.0f ? MathF.Min(damage, MathF.Max(0.0f, Health.Current - boundary)) : damage);

    }
    /// <summary>
    /// 被弾を受けた後に、HPの区切り、Break、怯みの順で反応を決める。
    /// HPが区切りに達したらそれ以上は減らさず、最後の区切りはQTEの部品、それ以外は区切りの部品へ任せる。
    /// </summary>
    /// <param name="damage">受けた被弾の情報</param>
    protected override void OnDamaged(DamageInfo damage) {

        // HPが0まで削られても、区切りの確認でHPを戻すため、生死では分岐しない。
        float boundary = Stages.Boundary(StageIndex);
        if (Health.Current <= boundary) {

            Health.Set(boundary);
            // Playerが倒れている時は、区切りでも演出を始めず、敗北の演出を優先する。
            if (Target.IsAlive) {

                EnterBoundary();

            }

            return;

        }

        // Breakゲージは与えたダメージと攻撃ごとのBreak量（強攻撃の溜め切りなど）だけで溜まる。画面で伝えていない距離・空中・予兆などの補正は掛けない。
        BossDamageOutcome outcome = Defense.Receive(damage.Damage, damage.BreakScale, damage.BreakGain);
        // 必ず怯ませる攻撃は、怯みの累積が足りなくても怯ませる（Breakになる時はBreakを優先する）。
        if (damage.ForceFlinch && outcome == BossDamageOutcome.None) {

            outcome = BossDamageOutcome.Flinch;

        }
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

        if (!state.PreventsFlinch || damage.ForceFlinch) {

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
    protected sealed override CharacterSettings LoadSettings(string profilePath) {

        _profile = BossProfile.Load(Assets, profilePath);
        LoadBossSettings(_profile);
        _profile.Character.FootOffset = -_profile.Model.FootLocalY * GameObject.Transform.Scale[1];
        return _profile.Character;

    }
    /// <summary>
    /// 再戦のために全ての状態と見た目を最初に戻す。
    /// </summary>
    protected sealed override void OnReset() {

        _bound?.StateMachine.Stop();
        _bound?.Timeline.Stop();
        _bound?.Strikes.Clear();
        _bound?.Projectiles.Clear();
        _bound?.Defense.Reset();
        _animationPause?.Reset();
        _bound?.Selector.Reset();
        World?.Release(BossTimeLayers.Timing);
        _bound?.Effects.StopAll();
        _aura?.Forget();
        StageIndex = 0;
        IdleState.PrepareOpening(null);
        ScriptedInvulnerable = false;
        ScriptedWeaponTrail = false;
        SuspendGravity = false;
        BarrierActive = false;
        Clash = null;
        ActionPrompt = null;
        TitleCardShown = false;
        NextRecovery = 0.0f;
        _bound?.StatusPresenter.Reset();
        _bound?.Animator.Reset();
        _locomotion?.Reset();
        OnBossReset();
        _needsInitialState = true;

    }
    /// <summary>
    /// 共通の部品を組み立てた直後に呼ぶ。派生クラスは固有の部品をここで作る。
    /// </summary>
    protected virtual void OnBossStarted() {

    }
    /// <summary>
    /// 共通のProfileを読んだ直後に呼ぶ。派生クラスは固有の設定をここで読む。
    /// </summary>
    /// <param name="profile">読み込んだProfile</param>
    protected virtual void LoadBossSettings(BossProfile profile) {

    }
    /// <summary>
    /// 再戦で共通の状態を戻した後に呼ぶ。派生クラスは固有の状態をここで戻す。
    /// </summary>
    protected virtual void OnBossReset() {

    }
    /// <summary>
    /// 攻撃の間の動き方を作る。既定は地上を歩いて近づく。飛ぶボスなどは派生クラスで差し替える。Profileを読んだ後に呼ぶ。
    /// </summary>
    /// <returns>このボスの動き方</returns>
    private protected virtual BossLocomotion CreateLocomotion() => new BossWalkLocomotion();
    /// <summary>
    /// Breakの状態を作る。既定は共通のBreak（膝をつく→待つ→立ち上がる）。
    /// </summary>
    /// <returns>Breakの状態</returns>
    private protected virtual IBossState CreateBreakState() => new BossBreakState();
    /// <summary>
    /// onFloorの判定を置く床の高さを取得する。既定は無し。床の高さが決まっているボスが上書きする。
    /// </summary>
    internal virtual float? StrikeFloorHeight => null;
    /// <summary>
    /// 小さな怯みのTimelineのPathを取得する。既定はProfileのhitReact。姿勢で変わるボスが上書きする。
    /// </summary>
    internal virtual string HitReactTimeline => Phase.HitReact.Length > 0 ? Phase.HitReact : _profile.Timelines.HitReact;
    /// <summary>
    /// 現在の段階の待機のClipを取得する。段階の指定が無ければModelのidleClip。
    /// </summary>
    internal string IdleClip => Phase.IdleClip.Length > 0 ? Phase.IdleClip : _profile.Model.IdleClip;
    /// <summary>
    /// 現在の段階の歩きのClipを取得する。段階の指定が無ければModelのwalkClip。
    /// </summary>
    internal string WalkClip => Phase.WalkClip.Length > 0 ? Phase.WalkClip : _profile.Model.WalkClip;
    /// <summary>
    /// 現在の段階のBreak中に繰り返すClipを取得する。段階の指定が無ければModelのbreakLoopClip。
    /// </summary>
    internal string BreakLoopClip => Phase.BreakLoopClip.Length > 0 ? Phase.BreakLoopClip : _profile.Model.BreakLoopClip;
    /// <summary>
    /// 現在の段階のBreakで崩れるTimelineのPathを取得する。
    /// </summary>
    internal string BreakDownTimeline => Phase.BreakDown.Length > 0 ? Phase.BreakDown : _profile.Timelines.BreakDown;
    /// <summary>
    /// 現在の段階のBreakから立ち直るTimelineのPathを取得する。
    /// </summary>
    internal string GetUpTimeline => Phase.GetUp.Length > 0 ? Phase.GetUp : _profile.Timelines.GetUp;

    /// <summary>
    /// 次の状態へ切り替える。
    /// </summary>
    /// <param name="next">遷移先の状態</param>
    internal void ChangeState(IBossState next) => Bound.StateMachine.Change(ReferenceEquals(next, IdleState) ? IdleOverride ?? next : next);
    /// <summary>
    /// 撃破へ進む。撃破演出の部品があればその状態へ、無ければ共通の撃破状態へ切り替える。
    /// </summary>
    internal void EnterFinisher() => ChangeState(FindSequence<IBossFinisherSequence>()?.State ?? DefeatState);
    /// <summary>
    /// 区切りの演出やQTEに勝った時に、次の場面へ持ち越さない蓄積・拘束・デバフとPlayerのスキルの領域を消す。HPやスキルの残量は戻さない。
    /// </summary>
    internal void ClearEncounterEffects() {

        Defense.Reset();
        Player.ClearEncounterEffects();
        Debuffs.Clear();
        Motor.ClearPositionHolds();

    }
    /// <summary>
    /// QTEの演出へ入る時に、位置の拘束だけを解く。炎の蓄積とBreakは残し、勝った時にClearEncounterEffectsで消す。
    /// 拘束する領域を先に消さないと、拘束を外しても次のFrameで掛け直され、演出の移動が止まる。
    /// </summary>
    internal void ReleaseRestraints() {

        Player.ReleaseRestraints();
        Debuffs.RemoveMovementRestrictions();
        Motor.ClearPositionHolds();

    }
    /// <summary>
    /// 区切りの演出を終えて次の段階へ進み、短い構えの後に戦闘へ戻る。
    /// </summary>
    internal void AdvanceStage() {

        StageIndex++;
        NextRecovery = Phase.RecoverySeconds;
        ChangeState(IdleState);

    }
    /// <summary>
    /// 同じGameObjectにある、今使える演出部品を探す。無ければnull。
    /// </summary>
    /// <typeparam name="T">探す演出部品の種類</typeparam>
    /// <returns>見つかった部品</returns>
    internal T? FindSequence<T>() where T : class, IBossSequence => GameObject.GetComponents<BossSequence>().OfType<T>().FirstOrDefault(sequence => sequence.CanRun);
    /// <summary>
    /// 床予兆の所有者へ投影表示を生成する。
    /// </summary>
    /// <param name="material">ロード中に準備した共有Material</param>
    /// <returns>呼出し元が解除する表示</returns>
    internal Decal CreateAreaDecal(Material material) => new(Core, material);
    /// <summary>
    /// 演出が所有して終了時に解放するネイティブ側の粒子を作る。
    /// </summary>
    /// <param name="path">Particle JSONのPath</param>
    /// <param name="position">発生位置</param>
    /// <param name="timeGroup">粒子の時間グループ</param>
    /// <returns>呼出元が所有するParticle</returns>
    internal NativeParticleEffect CreateCinematicParticle(string path, Vector3 position, string timeGroup = TimeGroups.Default) {

        NativeParticleEffect particle = Core.PlayParticleEffect(path, position);
        World?.TrackParticle(particle, timeGroup);
        return particle;

    }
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
        Effects.Spawn(_profile.Impact.Effect, victim.AimPoint, scale: _profile.Impact.Scale);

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
    /// 現在の状態とHPの段階に合わせて気の表示を更新する。QTE中は既存の再生を保つ。
    /// </summary>
    internal void UpdateAura() => _aura?.Refresh(IsAlive, CurrentAuraMode, Phase.Empower, Position);

    /// <summary>
    /// HPの区切りに達した時に、付いている演出部品へ任せる。最後の区切りはQTE、それ以外は区切りの部品。
    /// 部品が無い時は、最後の区切りなら撃破、それ以外なら段階を進めて戦闘を続ける。
    /// </summary>
    private void EnterBoundary() {

        if (Stages.IsFinal(StageIndex)) {

            // ピンチの回復など、QTEより先に一度だけ挟む演出があればそちらへ。
            if (FindSequence<IBossLastStandSequence>() is { Pending: true } stand) {

                ChangeState(stand.State);
                return;

            }

            if (FindSequence<IBossQteSequence>() is { } qte) {

                ChangeState(qte.State);
                return;

            }

            EnterFinisher();
            return;

        }

        if (FindSequence<IBossPhaseBreakSequence>() is { } phaseBreak) {

            ChangeState(phaseBreak.State);
            return;

        }

        AdvanceStage();

    }
    /// <summary>
    /// ボスの動き方と、攻撃が要求する相手の接地条件から候補にできるかを調べる。
    /// </summary>
    /// <param name="attack">抽選の候補</param>
    /// <returns>候補に残せる場合はtrue</returns>
    private bool CanSelectAttack(BossAttackSettings attack) => Locomotion.AllowsAttack(this, attack)
        && (attack.TargetFloorTolerance is not float tolerance
            || (Target.Motor.IsGrounded && StrikeFloorHeight is float floor && MathF.Abs(Target.Position.Y - floor) <= tolerance));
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

        if (IntroLandingFoot is null && FindSequence<IBossIntroSequence>()?.PlaysOnStart == true && !_introPlayed) {

            IntroLandingFoot = Position;
            SuspendGravity = true;
            Motor.Teleport(Position + Vector3.UnitY * 300.0f + Vector3.UnitY * FootOffset);

        }

        return true;

    }
    /// <summary>
    /// 開始時または再戦後の最初の状態へ入る。登場演出の部品があり、再生する条件なら登場から始める。
    /// </summary>
    private void EnterInitialState() {

        if (IdleOverride is { } controlled) {

            ChangeState(controlled);
            return;

        }

        IBossIntroSequence? intro = FindSequence<IBossIntroSequence>();
        bool playIntro = intro is not null && (intro.PlaysOnStart && !_introPlayed || intro.PlaysOnRestart && _introPlayed);
        _introPlayed = true;
        if (playIntro && intro is not null) {

            ChangeState(intro.State);
            return;

        }

        StatusPresenter.ShowHud();
        NextRecovery = Phase.RecoverySeconds;
        ChangeState(IdleState);

    }

}
