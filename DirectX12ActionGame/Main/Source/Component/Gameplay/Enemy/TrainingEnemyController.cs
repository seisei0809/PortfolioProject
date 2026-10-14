using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの操作を試すための練習用の敵。Playerへ近づき、予兆のあとにTimelineで定義した攻撃を出す。 Playerと同じCharacter / StateMachine / Action Timelineの仕組みで動く。
/// </summary>
[SceneComponent("TrainingEnemyController")]
public sealed class TrainingEnemyController : Character {

    /// <summary>
    /// 攻撃対象のPlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// Cameraイベントの送り先になるCamera RigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? cameraRig = null;
    /// <summary>
    /// Effectイベントの送り先になるGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;

    /// <summary>
    /// 読み込み済みのProfileを保持する。
    /// </summary>
    private TrainingEnemyProfile _profile = new();
    /// <summary>
    /// 状態を切り替える部品を保持する。
    /// </summary>
    private StateMachine<TrainingEnemyController>? _stateMachine;
    /// <summary>
    /// 色を書き換えるMaterialを保持する。Sceneで指定したModelのMaterialをそのまま使う。
    /// </summary>
    private Material? _bodyMaterial;
    /// <summary>
    /// Materialに設定されていた通常時のDiffuseColorを保持する。
    /// </summary>
    private float[] _normalColor = [1.0f, 1.0f, 1.0f, 1.0f];
    /// <summary>
    /// 被弾色を戻すまでの残り秒数を保持する。
    /// </summary>
    private float _hitFlashRemaining;
    /// <summary>
    /// 現在表示している色の種類を保持する。
    /// </summary>
    private float[]? _currentColor;
    /// <summary>
    /// Stateの見た目キーから素材色を解決する対応を保持する。
    /// </summary>
    private readonly Dictionary<string, float[]> _lookColors = [];
    /// <summary>
    /// 開始時のScaleを保持する。撃破演出の後に戻す。
    /// </summary>
    private float[] _baseScale = [1.0f, 1.0f, 1.0f];

    /// <summary>
    /// 予兆中かを取得する。HUDの表示に使う。
    /// </summary>
    public bool IsTelegraphing => Timeline.Active(TimelineWindowType.Telegraph)is not null;
    /// <summary>
    /// HUDへ表示する現在の行動名を取得する。
    /// </summary>
    public override string StateName => _stateMachine?.Current?.DisplayName ?? "Idle";

    /// <summary>
    /// 死亡中、または無敵時間窓の中かを取得する。
    /// </summary>
    protected override bool IsInvulnerable => !IsAlive || Timeline.Active(TimelineWindowType.Invincible)is not null;

    /// <summary>
    /// 攻撃対象のCharacterを取得する。
    /// </summary>
    internal Character? Target { get; private set; }
    /// <summary>
    /// 攻撃Timelineを取得する。
    /// </summary>
    internal ActionTimeline? AttackTimeline { get; private set; }
    /// <summary>
    /// Timeline再生部品を取得する。
    /// </summary>
    internal ActionTimelinePlayer Timeline { get; } = new();
    /// <summary>
    /// Timelineイベントの送り先をまとめた部品を取得する。
    /// </summary>
    internal TimelineEventDispatcher? Dispatcher { get; private set; }
    /// <summary>
    /// 接近速度を取得する。
    /// </summary>
    internal float ApproachSpeed => _profile.Ai.ApproachSpeed;
    /// <summary>
    /// Playerに気付く距離を取得する。
    /// </summary>
    internal float AggroRange => _profile.Ai.AggroRange;
    /// <summary>
    /// 攻撃を始める距離を取得する。
    /// </summary>
    internal float AttackRange => _profile.Ai.AttackRange;
    /// <summary>
    /// 攻撃間隔を取得する。
    /// </summary>
    internal float AttackInterval => _profile.Ai.AttackInterval;
    /// <summary>
    /// 怯む秒数を取得する。
    /// </summary>
    internal float StaggerSeconds => _profile.Stagger.Seconds;
    /// <summary>
    /// 近づくのをやめる距離の、攻撃距離に対する割合を取得する。
    /// </summary>
    internal float StopFactor => _profile.Ai.StopFactor;
    /// <summary>
    /// Playerに気付いている間の旋回速度（度/秒）を取得する。
    /// </summary>
    internal float AwareTurnSpeed => _profile.Ai.AwareTurnSpeed;
    /// <summary>
    /// Playerに気付いていない間の旋回速度（度/秒）を取得する。
    /// </summary>
    internal float UnawareTurnSpeed => _profile.Ai.UnawareTurnSpeed;
    /// <summary>
    /// Breakとして扱う怯みの秒数を取得する。
    /// </summary>
    internal float BreakThreshold => _profile.Stagger.BreakThreshold;
    /// <summary>
    /// 撃破演出の設定を取得する。
    /// </summary>
    internal TrainingEnemyDeathSettings DeathSettings => _profile.Death;
    /// <summary>
    /// 接近状態を取得する。
    /// </summary>
    internal EnemyChaseState ChaseState { get; } = new();
    /// <summary>
    /// 攻撃状態を取得する。
    /// </summary>
    internal EnemyAttackState AttackState { get; } = new();
    /// <summary>
    /// 怯み状態を取得する。
    /// </summary>
    internal EnemyStaggerState StaggerState { get; } = new();
    /// <summary>
    /// 撃破状態を取得する。
    /// </summary>
    internal EnemyDeadState DeadState { get; } = new();

    /// <summary>
    /// 参照・Timeline・Materialを解決し、接近状態から始める。
    /// </summary>
    public override void Start() {

        base.Start();
        if (target is null) {

            throw new InvalidDataException("TrainingEnemyController.target must reference the target GameObject.");

        }

        Target = target.GetComponent<Character>() ?? throw new InvalidDataException("TrainingEnemyController.target must have a Character.");
        AttackTimeline = ActionTimeline.Load(Assets, _profile.AttackTimeline);
        // Materialの差し替えはNative側でModel Resourceの組み直しになりFrameが止まるため、
        // 割り当て済みMaterialのDiffuseColorだけを書き換える。Parameterは描画時に毎回読まれる。
        _bodyMaterial = GameObject.GetComponent<ModelRenderer>()?.GetMaterial(0);
        if (_bodyMaterial is not null && _bodyMaterial.Parameters.TryGetValue("DiffuseColor", out float[]? diffuse) && diffuse.Length == 4) {

            _normalColor = diffuse;

        }

        _baseScale = [..GameObject.Transform.Scale];
        _lookColors["normal"] = _normalColor;
        _lookColors["break"] = _profile.Look.BreakColor;
        _lookColors["telegraph"] = _profile.Look.TelegraphColor;
        TimelineServices services = new();
        services.Add(Scene);
        services.Add<Character>(this);
        services.Add<PlayerCameraRig>(cameraRig?.GetComponent<PlayerCameraRig>());
        services.Add(effects?.GetComponent<EffectSpawner>());
        services.Add(Scene.GetComponents<ScreenEffectController>().FirstOrDefault());
        Dispatcher = new TimelineEventDispatcher(this, services);
        services.Add(new FairyAttackService.Builder().WithOwner(this).WithCameraRig(services.Get<PlayerCameraRig>()).WithEffects(services.Get<EffectSpawner>()).WithFairies([]).WithFairyReach(float.PositiveInfinity).WithDispatchFinal((value, victim, scale, direction) => Dispatcher.Dispatch(new TimelineDispatch() { TimelineEvent = value, Target = victim, OnFairyHit = null, EffectScale = scale, AttackDirection = direction })).Build());
        _stateMachine = new StateMachine<TrainingEnemyController>(this);
        _stateMachine.Change(ChaseState);

    }
    /// <summary>
    /// 現在の状態と重力を進め、予兆・被弾の見た目を更新する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        // 行動はこの敵の時間倍率に従う。WorldTimeがこの敵のGroupを遅くすると、状態・Timeline・重力・Hit Stopがそろって遅くなる。
        float actionDelta = ConsumeHitStop(deltaSeconds * TimeScale);
        _stateMachine!.Tick(actionDelta);
        // 撃破演出は高さを自分で下げるため、接地処理で元の高さへ戻さない。
        if (_stateMachine.Current != DeadState) {

            Motor.StepVertical(actionDelta);

        }

        _hitFlashRemaining = Math.Max(0.0f, _hitFlashRemaining - deltaSeconds);
        UpdateLook();

    }
    /// <summary>
    /// 状態を終了してから破棄する。
    /// </summary>
    public override void OnDestroy() {

        _stateMachine?.Stop();
        base.OnDestroy();

    }

    /// <summary>
    /// 被弾で白く光らせ、SuperArmor中でなければ怯ませる。HPが尽きたら撃破へ移る。
    /// </summary>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    protected override void OnDamaged(DamageInfo damage) {

        _hitFlashRemaining = _profile.Look.HitFlashSeconds;
        if (!IsAlive) {

            _stateMachine!.Change(DeadState);
            return;

        }

        // 継続Damageのように怯ませない攻撃は、色の変化だけで行動は止めない。
        if (!damage.Flinch) {

            return;

        }

        // 通常の被弾はSuper Armor中なら止まらない。妖精のburstのStaggerはSuper Armorでも止める。
        bool forced = damage.Stagger > 0.0f;
        if (!forced && Timeline.Active(TimelineWindowType.SuperArmor)is not null) {

            return;

        }

        float seconds = MathF.Max(_profile.Stagger.Seconds, damage.Stagger);
        if (_stateMachine!.Current == StaggerState) {

            StaggerState.Extend(damage, seconds);
            return;

        }

        StaggerState.Prepare(damage, seconds);
        _stateMachine.Change(StaggerState);

    }
    /// <summary>
    /// 攻撃の命中時に、TimelineのHitEventsを命中した相手に向けて実行する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    protected override void OnHitLanded(Character target, TimelineWindow window) {

        foreach (TimelineEvent hitEvent in AttackTimeline!.HitEvents) {

            Dispatcher?.Dispatch(new TimelineDispatch() { TimelineEvent = hitEvent, Target = target });

        }

    }
    /// <summary>
    /// Profile JSONを読み、共通の調整値を返す。
    /// </summary>
    /// <param name = "profilePath">読み込むCharacter ProfileのAsset Path</param>
    /// <returns>共通の調整値</returns>
    protected override CharacterSettings LoadSettings(string profilePath) {

        _profile = TrainingEnemyProfile.Load(Assets, profilePath);
        return _profile.Character;

    }
    /// <summary>
    /// 再戦のために見た目と状態を戻す。
    /// </summary>
    protected override void OnReset() {

        _stateMachine?.Stop();
        Timeline.Stop();
        GameObject.Transform.Scale = [.._baseScale];
        _hitFlashRemaining = 0.0f;
        _stateMachine?.Change(ChaseState);

    }

    /// <summary>
    /// 次の状態へ切り替える。
    /// </summary>
    /// <param name = "next">遷移先の行動State</param>
    internal void ChangeState(IState<TrainingEnemyController> next) {

        _stateMachine!.Change(next);

    }
    /// <summary>
    /// 状態から攻撃判定の時間窓を切り替える。
    /// </summary>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    internal void SetActiveHitWindow(TimelineWindow? window) {

        if (window is null) {

            EndHitWindow();
            return;

        }

        SetHitWindow(window);

    }
    /// <summary>
    /// 撃破演出用に、開始時のScaleへ係数を掛けて縦に潰し、足元が地面に残るよう中心を下げる。
    /// </summary>
    /// <param name = "heightScale">敵のVisualに合わせる縦方向倍率</param>
    /// <param name = "groundCenterY">接地時のCharacter中心のWorld高さ</param>
    internal void SetCrush(float heightScale, float groundCenterY) {

        GameObject.Transform.Scale = [_baseScale[0] * (2.0f - heightScale), _baseScale[1] * heightScale, _baseScale[2] * (2.0f - heightScale)];
        GameObject.Transform.Position[1] = groundCenterY - FootOffset * (1.0f - heightScale);

    }
    /// <summary>
    /// Profileで選んだ攻撃方針を生成する。
    /// </summary>
    /// <returns>攻撃方針</returns>
    internal IAttackPattern CreateAttackPattern() => AttackPatternRegistry.Create(_profile.Ai.Type, this);

    /// <summary>
    /// 被弾・予兆・通常のどの色を表示するかを決め、変わった時だけDiffuseColorを書き換える。
    /// </summary>
    private void UpdateLook() {

        // 表示名から行動の種類を推測せず、Stateが公開する見た目のキーを解決する。
        string key = _stateMachine?.Current?.VisualKey ?? "normal";
        float[] color = _hitFlashRemaining > 0 ? _profile.Look.HitFlashColor : _lookColors.GetValueOrDefault(key, _normalColor);
        if (ReferenceEquals(color, _currentColor) || _bodyMaterial is null) {

            return;

        }

        _currentColor = color;
        _bodyMaterial.SetVector4("DiffuseColor", new Vector4(color[0], color[1], color[2], color[3]));

    }

}
