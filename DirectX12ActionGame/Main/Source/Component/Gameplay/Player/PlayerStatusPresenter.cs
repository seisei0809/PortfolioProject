namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// StateとSkillの公開情報からHUD用の表示モデルを作る。
/// </summary>
public sealed class PlayerStatusPresenter {

    /// <summary>
    /// 表示元のPlayerを保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// targetingの表示元を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// staminaの表示元を保持する。
    /// </summary>
    private readonly PlayerStamina _stamina;
    /// <summary>
    /// elementsの表示元を保持する。
    /// </summary>
    private readonly PlayerElementController _elements;
    /// <summary>
    /// justDodgeの表示元を保持する。
    /// </summary>
    private readonly PlayerJustDodgeHandler _justDodge;
    /// <summary>
    /// comboの表示元を保持する。
    /// </summary>
    private readonly PlayerComboTracker _combo;
    /// <summary>
    /// skillsの表示元を保持する。
    /// </summary>
    private readonly PlayerSkills _skills;
    /// <summary>
    /// 現在のStateを取得する機能を保持する。
    /// </summary>
    private readonly Func<IState<PlayerStateLifetime>?> _state;
    /// <summary>
    /// 現在のスキルを取得する機能を保持する。
    /// </summary>
    private readonly Func<PlayerSkill?> _skill;

    /// <summary>
    /// Lock-on相手を取得する。
    /// </summary>
    public LockOnTarget? LockOnTarget => _targeting.LockOnTarget;
    /// <summary>
    /// 陣営を取得する。
    /// </summary>
    public int Team => _owner.Team;
    /// <summary>
    /// 表示元が準備できているかを取得する。
    /// </summary>
    public bool IsRuntimeReady => _owner.IsRuntimeReady;
    /// <summary>
    /// 公開された表示情報から不変の表示モデルを作る。
    /// </summary>
    public PlayerStatusSnapshot Snapshot => new() {

        HealthCurrent = _owner.HealthCurrent,
        HealthMaximum = _owner.HealthMaximum,
        StaminaCurrent = _stamina.Current,
        StaminaMaximum = _stamina.Maximum,
        ElementName = _elements.Current.DisplayName,
        SkillStatus = _state()?.StatusText ?? _skill()?.StatusText ?? string.Empty,
        StateName = _state()?.DisplayName ?? string.Empty,
        JustDodgeRemaining = _justDodge.DisplayRemaining,
        HeavyCooldownRemaining = _combo.HeavyCooldownRemaining

    };

    /// <summary>
    /// 対象の炎の数を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>炎の数</returns>
    public int CountMarks(Character target) => _skills.CountStacks(target);

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerStatusPresenterへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerStatusPresenter(Builder builder) {

        Character owner = builder.Owner;
        Func<IState<PlayerStateLifetime>?> state = builder.State;
        Func<PlayerSkill?> skill = builder.Skill;
        PlayerTargeting targeting = builder.Targeting;
        PlayerStamina stamina = builder.Stamina;
        PlayerElementController elements = builder.Elements;
        PlayerJustDodgeHandler justDodge = builder.JustDodge;
        PlayerComboTracker combo = builder.Combo;
        PlayerSkills skills = builder.Skills;
        _owner = owner;
        _targeting = targeting;
        _stamina = stamina;
        _elements = elements;
        _justDodge = justDodge;
        _combo = combo;
        _skills = skills;
        _state = state;
        _skill = skill;

    }

    /// <summary>
    /// PlayerStatusPresenterの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    internal sealed class Builder {

        /// <summary>
        /// 行動を所有するCharacterまたはStateのLifecycleを保持する。
        /// </summary>
        private Character? _owner;
        /// <summary>
        /// 現在の行動Stateを取得する関数を保持する。
        /// </summary>
        private Func<IState<PlayerStateLifetime>?>? _state;
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        private Func<PlayerSkill?>? _skill;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを保持する。
        /// </summary>
        private PlayerStamina? _stamina;
        /// <summary>
        /// 属性の選択と通常・強Timelineを同期する管理を保持する。
        /// </summary>
        private PlayerElementController? _elements;
        /// <summary>
        /// 成立通知と世界・画面の解除を管理する部品を保持する。
        /// </summary>
        private PlayerJustDodgeHandler? _justDodge;
        /// <summary>
        /// 通常段・強段と再開待ちを保持するコンボ履歴を保持する。
        /// </summary>
        private PlayerComboTracker? _combo;
        /// <summary>
        /// 構築に必要なSkillsを保持する。
        /// </summary>
        private PlayerSkills? _skills;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal Character Owner => _owner!;
        /// <summary>
        /// 現在の行動Stateを取得する関数を保持する。
        /// </summary>
        internal Func<IState<PlayerStateLifetime>?> State => _state!;
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal Func<PlayerSkill?> Skill => _skill!;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => _targeting!;
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを保持する。
        /// </summary>
        internal PlayerStamina Stamina => _stamina!;
        /// <summary>
        /// 現在属性と攻撃Timelineを管理する部品を保持する。
        /// </summary>
        internal PlayerElementController Elements => _elements!;
        /// <summary>
        /// 成立通知と世界・画面の解除を管理する部品を保持する。
        /// </summary>
        internal PlayerJustDodgeHandler JustDodge => _justDodge!;
        /// <summary>
        /// 通常段・強段と再開待ちを保持するコンボ履歴を保持する。
        /// </summary>
        internal PlayerComboTracker Combo => _combo!;
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal PlayerSkills Skills => _skills!;

        /// <summary>
        /// 行動と描画の基準となる所有者を指定する。
        /// </summary>
        /// <param name = "value">行動と描画の基準となる所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithOwner(Character value) {

            _owner = value;
            return this;

        }
        /// <summary>
        /// 現在の行動Stateを取得する関数を指定する。
        /// </summary>
        /// <param name = "value">現在の行動Stateを取得する関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithState(Func<IState<PlayerStateLifetime>?> value) {

            _state = value;
            return this;

        }
        /// <summary>
        /// 属性に対応するスキル実行部品を指定する。
        /// </summary>
        /// <param name = "value">属性に対応するスキル実行部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSkill(Func<PlayerSkill?> value) {

            _skill = value;
            return this;

        }
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を指定する。
        /// </summary>
        /// <param name = "value">射程内の相手とLock-onを解決する照準契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithTargeting(PlayerTargeting value) {

            _targeting = value;
            return this;

        }
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを指定する。
        /// </summary>
        /// <param name = "value">属性別の最大値と回避消費を管理するスタミナ</param>
        /// <returns>このBuilder</returns>
        public Builder WithStamina(PlayerStamina value) {

            _stamina = value;
            return this;

        }
        /// <summary>
        /// 現在属性と攻撃Timelineを管理する部品を指定する。
        /// </summary>
        /// <param name = "value">現在属性と攻撃Timelineを管理する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithElements(PlayerElementController value) {

            _elements = value;
            return this;

        }
        /// <summary>
        /// 成立通知と世界・画面の解除を管理する部品を指定する。
        /// </summary>
        /// <param name = "value">成立通知と世界・画面の解除を管理する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithJustDodge(PlayerJustDodgeHandler value) {

            _justDodge = value;
            return this;

        }
        /// <summary>
        /// 通常段・強段と再開待ちを保持するコンボ履歴を指定する。
        /// </summary>
        /// <param name = "value">通常段・強段と再開待ちを保持するコンボ履歴</param>
        /// <returns>このBuilder</returns>
        public Builder WithCombo(PlayerComboTracker value) {

            _combo = value;
            return this;

        }
        /// <summary>
        /// 属性に対応するスキル実行部品を指定する。
        /// </summary>
        /// <param name = "value">属性に対応するスキル実行部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSkills(PlayerSkills value) {

            _skills = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerStatusPresenter</returns>
        public PlayerStatusPresenter Build() {

            List<string> missing = [];
            if (_owner is null) {

                missing.Add(nameof(Owner));

            }

            if (_state is null) {

                missing.Add(nameof(State));

            }

            if (_skill is null) {

                missing.Add(nameof(Skill));

            }

            if (_targeting is null) {

                missing.Add(nameof(Targeting));

            }

            if (_stamina is null) {

                missing.Add(nameof(Stamina));

            }

            if (_elements is null) {

                missing.Add(nameof(Elements));

            }

            if (_justDodge is null) {

                missing.Add(nameof(JustDodge));

            }

            if (_combo is null) {

                missing.Add(nameof(Combo));

            }

            if (_skills is null) {

                missing.Add(nameof(Skills));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerStatusPresenter.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerStatusPresenter(this);

        }

    }

}
