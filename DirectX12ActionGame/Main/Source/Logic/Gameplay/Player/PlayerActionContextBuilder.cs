namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerActionContextの依存と開始設定を名前付きで組み立てる。
/// </summary>
internal sealed class PlayerActionContextBuilder {

    /// <summary>
    /// World位置・Yaw・速度を扱う移動契約を保持する。
    /// </summary>
    private PlayerMotion? _motion;
    /// <summary>
    /// 構築に必要なActorを保持する。
    /// </summary>
    private ICombatant? _actor;
    /// <summary>
    /// 現在Stateと遷移を管理する状態機械を保持する。
    /// </summary>
    private StateMachine<PlayerStateLifetime>? _machine;
    /// <summary>
    /// 検証済みPlayer Profileを保持する。
    /// </summary>
    private PlayerProfile? _profile;
    /// <summary>
    /// 通常段・強段と再開待ちを保持するコンボ履歴を保持する。
    /// </summary>
    private PlayerComboTracker? _combo;
    /// <summary>
    /// ジャンプごとの空中コンボ・回避の使用履歴を保持する。
    /// </summary>
    private PlayerAirborne? _airborne;
    /// <summary>
    /// 現在のLock-on相手を保持する照準管理を保持する。
    /// </summary>
    private PlayerLockOn? _lockOn;
    /// <summary>
    /// 属性別の最大値と回避消費を管理するスタミナを保持する。
    /// </summary>
    private PlayerStamina? _stamina;
    /// <summary>
    /// 構築に必要なSkillsを保持する。
    /// </summary>
    private PlayerSkills? _skills;
    /// <summary>
    /// 回避の無敵・移動・取消窓のTimelineを保持する。
    /// </summary>
    private ActionTimeline? _dodgeTimeline;
    /// <summary>
    /// 移動意図と先行入力を読み取る契約を保持する。
    /// </summary>
    private PlayerInputReader? _input;
    /// <summary>
    /// StateMachineの共通Lifecycle Markerを保持する。
    /// </summary>
    private PlayerStateLifetime? _stateContext;
    /// <summary>
    /// 型付きPlayerActionContextBuilderからStateを生成するFactoryを保持する。
    /// </summary>
    private PlayerStateFactory? _states;
    /// <summary>
    /// 空中行動中に足元へ出すVisualを保持する。
    /// </summary>
    private SkillVisual? _platform;
    /// <summary>
    /// 属性の選択と通常・強Timelineを同期する管理を保持する。
    /// </summary>
    private PlayerElementController? _elements;
    /// <summary>
    /// Scene内の戦闘対象を登録する一覧を保持する。
    /// </summary>
    private CombatRegistry? _registry;

    /// <summary>
    /// 位置・向き・速度を扱う移動契約を保持する。
    /// </summary>
    internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
    /// <summary>
    /// 行動と描画の基準となる所有者を保持する。
    /// </summary>
    internal ICombatant Actor => BuilderValidation.Required(_actor, nameof(Actor));
    /// <summary>
    /// 現在Stateと遷移を管理する状態機械を保持する。
    /// </summary>
    internal StateMachine<PlayerStateLifetime> Machine => BuilderValidation.Required(_machine, nameof(Machine));
    /// <summary>
    /// 検証済みAssetの設定を保持する。
    /// </summary>
    internal PlayerProfile Profile => BuilderValidation.Required(_profile, nameof(Profile));
    /// <summary>
    /// 通常段・強段と再開待ちを保持するコンボ履歴を保持する。
    /// </summary>
    internal PlayerComboTracker Combo => BuilderValidation.Required(_combo, nameof(Combo));
    /// <summary>
    /// ジャンプごとの空中コンボ・回避の使用履歴を保持する。
    /// </summary>
    internal PlayerAirborne Airborne => BuilderValidation.Required(_airborne, nameof(Airborne));
    /// <summary>
    /// 現在のLock-on相手を保持する照準管理を保持する。
    /// </summary>
    internal PlayerLockOn LockOn => BuilderValidation.Required(_lockOn, nameof(LockOn));
    /// <summary>
    /// 属性別の最大値と回避消費を管理するスタミナを保持する。
    /// </summary>
    internal PlayerStamina Stamina => BuilderValidation.Required(_stamina, nameof(Stamina));
    /// <summary>
    /// 属性に対応するスキル実行部品を保持する。
    /// </summary>
    internal PlayerSkills Skills => BuilderValidation.Required(_skills, nameof(Skills));
    /// <summary>
    /// 回避の無敵・移動・取消窓のTimelineを保持する。
    /// </summary>
    internal ActionTimeline DodgeTimeline => BuilderValidation.Required(_dodgeTimeline, nameof(DodgeTimeline));
    /// <summary>
    /// 先行入力と移動意図を読み取る入力契約を保持する。
    /// </summary>
    internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
    /// <summary>
    /// StateMachineの共通Lifecycle Markerを保持する。
    /// </summary>
    internal PlayerStateLifetime StateContext => BuilderValidation.Required(_stateContext, nameof(StateContext));
    /// <summary>
    /// 狭い契約からStateを生成するFactoryを保持する。
    /// </summary>
    internal PlayerStateFactory States => BuilderValidation.Required(_states, nameof(States));
    /// <summary>
    /// 空中行動中に足元へ出すVisualを保持する。
    /// </summary>
    internal SkillVisual? Platform => _platform;
    /// <summary>
    /// 現在属性と攻撃Timelineを管理する部品を保持する。
    /// </summary>
    internal PlayerElementController Elements => BuilderValidation.Required(_elements, nameof(Elements));
    /// <summary>
    /// Scene内の戦闘対象を登録する一覧を保持する。
    /// </summary>
    internal CombatRegistry Registry => BuilderValidation.Required(_registry, nameof(Registry));

    /// <summary>
    /// 位置・向き・速度を扱う移動契約を指定する。
    /// </summary>
    /// <param name = "value">位置・向き・速度を扱う移動契約</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithMotion(PlayerMotion value) {

        _motion = value;
        return this;

    }
    /// <summary>
    /// 行動と描画の基準となる所有者を指定する。
    /// </summary>
    /// <param name = "value">行動と描画の基準となる所有者</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithActor(ICombatant value) {

        _actor = value;
        return this;

    }
    /// <summary>
    /// 現在Stateと遷移を管理する状態機械を指定する。
    /// </summary>
    /// <param name = "value">現在Stateと遷移を管理する状態機械</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithMachine(StateMachine<PlayerStateLifetime> value) {

        _machine = value;
        return this;

    }
    /// <summary>
    /// 検証済みAssetの設定を指定する。
    /// </summary>
    /// <param name = "value">検証済みAssetの設定</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithProfile(PlayerProfile value) {

        _profile = value;
        return this;

    }
    /// <summary>
    /// 通常段・強段と再開待ちを保持するコンボ履歴を指定する。
    /// </summary>
    /// <param name = "value">通常段・強段と再開待ちを保持するコンボ履歴</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithCombo(PlayerComboTracker value) {

        _combo = value;
        return this;

    }
    /// <summary>
    /// ジャンプごとの空中コンボ・回避の使用履歴を指定する。
    /// </summary>
    /// <param name = "value">ジャンプごとの空中コンボ・回避の使用履歴</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithAirborne(PlayerAirborne value) {

        _airborne = value;
        return this;

    }
    /// <summary>
    /// 現在のLock-on相手を保持する照準管理を指定する。
    /// </summary>
    /// <param name = "value">現在のLock-on相手を保持する照準管理</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithLockOn(PlayerLockOn value) {

        _lockOn = value;
        return this;

    }
    /// <summary>
    /// 属性別の最大値と回避消費を管理するスタミナを指定する。
    /// </summary>
    /// <param name = "value">属性別の最大値と回避消費を管理するスタミナ</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithStamina(PlayerStamina value) {

        _stamina = value;
        return this;

    }
    /// <summary>
    /// 属性に対応するスキル実行部品を指定する。
    /// </summary>
    /// <param name = "value">属性に対応するスキル実行部品</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithSkills(PlayerSkills value) {

        _skills = value;
        return this;

    }
    /// <summary>
    /// 回避の無敵・移動・取消窓のTimelineを指定する。
    /// </summary>
    /// <param name = "value">回避の無敵・移動・取消窓のTimeline</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithDodgeTimeline(ActionTimeline value) {

        _dodgeTimeline = value;
        return this;

    }
    /// <summary>
    /// 先行入力と移動意図を読み取る入力契約を指定する。
    /// </summary>
    /// <param name = "value">先行入力と移動意図を読み取る入力契約</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithInput(PlayerInputReader value) {

        _input = value;
        return this;

    }
    /// <summary>
    /// StateMachineの共通Lifecycle Markerを指定する。
    /// </summary>
    /// <param name = "value">StateMachineの共通Lifecycle Marker</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithStateContext(PlayerStateLifetime value) {

        _stateContext = value;
        return this;

    }
    /// <summary>
    /// 狭い契約からStateを生成するFactoryを指定する。
    /// </summary>
    /// <param name = "value">狭い契約からStateを生成するFactory</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithStates(PlayerStateFactory value) {

        _states = value;
        return this;

    }
    /// <summary>
    /// 空中行動中に足元へ出すVisualを指定する。
    /// </summary>
    /// <param name = "value">空中行動中に足元へ出すVisual</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithPlatform(SkillVisual? value) {

        _platform = value;
        return this;

    }
    /// <summary>
    /// 現在属性と攻撃Timelineを管理する部品を指定する。
    /// </summary>
    /// <param name = "value">現在属性と攻撃Timelineを管理する部品</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithElements(PlayerElementController value) {

        _elements = value;
        return this;

    }
    /// <summary>
    /// Scene内の戦闘対象を登録する一覧を指定する。
    /// </summary>
    /// <param name = "value">Scene内の戦闘対象を登録する一覧</param>
    /// <returns>このPlayerActionContextBuilder</returns>
    public PlayerActionContextBuilder WithRegistry(CombatRegistry value) {

        _registry = value;
        return this;

    }
    /// <summary>
    /// 不足項目をまとめて検証し、構築値を固定する。
    /// </summary>
    /// <returns>検証済みのPlayerActionContext</returns>
    public PlayerActionContext Build() {

        List<string> missing = [];
        if (_motion is null) {

            missing.Add(nameof(Motion));

        }

        if (_actor is null) {

            missing.Add(nameof(Actor));

        }

        if (_machine is null) {

            missing.Add(nameof(Machine));

        }

        if (_profile is null) {

            missing.Add(nameof(Profile));

        }

        if (_combo is null) {

            missing.Add(nameof(Combo));

        }

        if (_airborne is null) {

            missing.Add(nameof(Airborne));

        }

        if (_lockOn is null) {

            missing.Add(nameof(LockOn));

        }

        if (_stamina is null) {

            missing.Add(nameof(Stamina));

        }

        if (_skills is null) {

            missing.Add(nameof(Skills));

        }

        if (_dodgeTimeline is null) {

            missing.Add(nameof(DodgeTimeline));

        }

        if (_input is null) {

            missing.Add(nameof(Input));

        }

        if (_stateContext is null) {

            missing.Add(nameof(StateContext));

        }

        if (_states is null) {

            missing.Add(nameof(States));

        }

        if (_elements is null) {

            missing.Add(nameof(Elements));

        }

        if (_registry is null) {

            missing.Add(nameof(Registry));

        }

        if (missing.Count > 0) {

            throw new InvalidOperationException("PlayerActionContext.PlayerActionContextBuilderの必須設定が不足しています: " + string.Join(", ", missing));

        }

        return new PlayerActionContext(this);

    }

}
