using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 行動調整の部品を個別に受け取り、Controllerを参照しない。
/// </summary>
internal sealed class PlayerActionContext {

    /// <summary>
    /// 自分の位置の取得元を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// 準備状態の取得元を保持する。
    /// </summary>
    private readonly ICombatant _actor;
    /// <summary>
    /// 状態機械を保持する。
    /// </summary>
    private readonly StateMachine<PlayerStateLifetime> _machine;

    /// <summary>
    /// Profileの部品を取得する。
    /// </summary>
    public PlayerProfile Profile { get; }
    /// <summary>
    /// Comboの部品を取得する。
    /// </summary>
    public PlayerComboTracker Combo { get; }
    /// <summary>
    /// Airborneの部品を取得する。
    /// </summary>
    public PlayerAirborne Airborne { get; }
    /// <summary>
    /// LocomotionStateの部品を取得する。
    /// </summary>
    public PlayerLocomotionState LocomotionState => States.LocomotionState;
    /// <summary>
    /// LockOnの部品を取得する。
    /// </summary>
    public PlayerLockOn LockOn { get; }
    /// <summary>
    /// Staminaの部品を取得する。
    /// </summary>
    public PlayerStamina Stamina { get; }
    /// <summary>
    /// Skillsの部品を取得する。
    /// </summary>
    public PlayerSkills Skills { get; }
    /// <summary>
    /// DodgeTimelineの部品を取得する。
    /// </summary>
    public ActionTimeline DodgeTimeline { get; }
    /// <summary>
    /// Inputの部品を取得する。
    /// </summary>
    public PlayerInputReader Input { get; }
    /// <summary>
    /// StateContextの部品を取得する。
    /// </summary>
    public PlayerStateLifetime StateContext { get; }
    /// <summary>
    /// Statesの部品を取得する。
    /// </summary>
    public PlayerStateFactory States { get; }
    /// <summary>
    /// Platformの部品を取得する。
    /// </summary>
    public SkillVisual? Platform { get; }
    /// <summary>
    /// 移動と接地を扱うCharacterMotorを取得する。
    /// </summary>
    public CharacterMotor Motor => _motion.Motor;
    /// <summary>
    /// 現在の属性の通常攻撃を取得する。
    /// </summary>
    public ActionTimeline[] ComboTimelines => Elements.Normal;
    /// <summary>
    /// 現在の属性の強攻撃を取得する。
    /// </summary>
    public ActionTimeline[] HeavyTimelines => Elements.Heavy;
    /// <summary>
    /// 現在の属性を取得する。
    /// </summary>
    public ElementDefinition ElementSettings => Elements.Current;
    /// <summary>
    /// 現在の属性IDを取得する。
    /// </summary>
    public string Element => Elements.Current.Id;
    /// <summary>
    /// 位置を取得する。
    /// </summary>
    public Vector3 Position => _motion.Position;
    /// <summary>
    /// 前方を取得する。
    /// </summary>
    public Vector3 Forward => _motion.Forward;
    /// <summary>
    /// 移動入力を取得する。
    /// </summary>
    public Vector3 MoveInput => Input.MoveInput;
    /// <summary>
    /// 準備状態を取得する。
    /// </summary>
    public bool IsRuntimeReady => _actor.IsRuntimeReady;
    /// <summary>
    /// 相手一覧を取得する。
    /// </summary>
    public IReadOnlyList<LockOnTarget> Targets => Registry.Targets;
    /// <summary>
    /// 現在の状態を取得する。
    /// </summary>
    public IState<PlayerStateLifetime>? CurrentState => _machine.Current;

    /// <summary>
    /// Elementsの部品を取得する。
    /// </summary>
    private PlayerElementController Elements { get; }
    /// <summary>
    /// Registryの部品を取得する。
    /// </summary>
    private CombatRegistry Registry { get; }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerActionContextへ固定する。
    /// </summary>
    /// <param name="builder">必須項目を確認した構築設定</param>
    internal PlayerActionContext(PlayerActionContextBuilder builder) {

        PlayerMotion motion = builder.Motion;
        ICombatant actor = builder.Actor;
        StateMachine<PlayerStateLifetime> machine = builder.Machine;
        PlayerProfile profile = builder.Profile;
        PlayerComboTracker combo = builder.Combo;
        PlayerAirborne airborne = builder.Airborne;
        PlayerLockOn lockOn = builder.LockOn;
        PlayerStamina stamina = builder.Stamina;
        PlayerSkills skills = builder.Skills;
        ActionTimeline dodgeTimeline = builder.DodgeTimeline;
        PlayerInputReader input = builder.Input;
        PlayerStateLifetime stateContext = builder.StateContext;
        PlayerStateFactory states = builder.States;
        SkillVisual? platform = builder.Platform;
        PlayerElementController elements = builder.Elements;
        CombatRegistry registry = builder.Registry;
        _motion = motion;
        _actor = actor;
        _machine = machine;
        Profile = profile;
        Combo = combo;
        Airborne = airborne;
        LockOn = lockOn;
        Stamina = stamina;
        Skills = skills;
        DodgeTimeline = dodgeTimeline;
        Input = input;
        StateContext = stateContext;
        States = states;
        Platform = platform;
        Elements = elements;
        Registry = registry;

    }

    /// <summary>
    /// コンボ終了処理を挟んで状態を切り替える。
    /// </summary>
    /// <param name="next">次の状態</param>
    public void ChangeState(IState<PlayerStateLifetime> next) {

        // コンボと足場を次の通常攻撃や回避へ引き継がない行動へ移る時だけ、コンボと足場を終える。
        if (_machine.Current is PlayerState { CarriesComboState: true } && next is not PlayerState { CarriesComboState: true }) {

            Combo.Finish();
            Input.AttackBuffer?.Clear();
            Input.HeavyBuffer?.Clear();
            EndAirPlatform();

        }

        _machine.Change(next);

    }

    /// <summary>
    /// 攻撃開始や着地で水平の慣性を消し、以前の速度が落下で復活しないようにする。
    /// </summary>
    internal void StopHorizontalMotion() => _motion.HorizontalVelocity = Vector3.Zero;
    /// <summary>
    /// 地上からのジャンプの踏み切りで、直前の水平速度の大きさを残したまま体の正面へ向け直す。
    /// </summary>
    internal void AimHorizontalVelocityForward() {

        // 速さは入力の移動速度（補正込み）を使い、向きは踏み切り時点で体が向いている方向にする。
        float speed = _motion.HorizontalVelocity.Length();
        Vector3 facing = GameMath.FlatDirection(_motion.Forward, 0.0f, Vector3.Zero);
        _motion.HorizontalVelocity = facing * speed;

    }
    /// <summary>
    /// 空中足場を消し、重力を再開する。コンボの使用権は戻さない。
    /// </summary>
    internal void EndAirPlatform() {

        Platform?.Hide();
        Airborne.EndPlatform();
        if (IsRuntimeReady) {

            Motor.SuspendGravity = false;

        }

    }

}
