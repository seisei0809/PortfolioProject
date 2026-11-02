using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 現在属性とスキルの公開情報からHUD用の表示モデルを作る。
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
    /// skillsの表示元を保持する。
    /// </summary>
    private readonly PlayerSkills _skills;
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
        DodgeStaminaCost = _stamina.DodgeCost,
        SkillGauge = _skill()?.GaugeRatio ?? 0.0f,
        ElementId = _elements.Current.Id,
        ElementColor = CurrentElementColor()

    };

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerStatusPresenterへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerStatusPresenter(Builder builder) {

        Character owner = builder.Owner;
        Func<PlayerSkill?> skill = builder.Skill;
        PlayerTargeting targeting = builder.Targeting;
        PlayerStamina stamina = builder.Stamina;
        PlayerElementController elements = builder.Elements;
        PlayerSkills skills = builder.Skills;
        _owner = owner;
        _targeting = targeting;
        _stamina = stamina;
        _elements = elements;
        _skills = skills;
        _skill = skill;

    }

    /// <summary>
    /// 対象の炎の数を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>炎の数</returns>
    public int CountMarks(Character target) => _skills.CountStacks(target);

    /// <summary>
    /// 現在属性の光の色を、Profileの値からアルファ1のRGBAとして返す。
    /// </summary>
    /// <returns>現在属性の表示色</returns>
    private Vector4 CurrentElementColor() {

        float[] color = _elements.Current.LightColor;
        return new Vector4(color[0], color[1], color[2], 1.0f);

    }

    /// <summary>
    /// PlayerStatusPresenterの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    internal sealed class Builder {

        /// <summary>
        /// 所有するCharacterを保持する。
        /// </summary>
        private Character? _owner;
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
        /// 構築に必要なSkillsを保持する。
        /// </summary>
        private PlayerSkills? _skills;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal Character Owner => BuilderValidation.Required(_owner, nameof(Owner));
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal Func<PlayerSkill?> Skill => BuilderValidation.Required(_skill, nameof(Skill));
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => BuilderValidation.Required(_targeting, nameof(Targeting));
        /// <summary>
        /// 属性別の最大値と回避消費を管理するスタミナを保持する。
        /// </summary>
        internal PlayerStamina Stamina => BuilderValidation.Required(_stamina, nameof(Stamina));
        /// <summary>
        /// 現在属性と攻撃Timelineを管理する部品を保持する。
        /// </summary>
        internal PlayerElementController Elements => BuilderValidation.Required(_elements, nameof(Elements));
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal PlayerSkills Skills => BuilderValidation.Required(_skills, nameof(Skills));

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

            if (_skills is null) {

                missing.Add(nameof(Skills));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerStatusPresenter.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerStatusPresenter(this);

        }

    }

}
