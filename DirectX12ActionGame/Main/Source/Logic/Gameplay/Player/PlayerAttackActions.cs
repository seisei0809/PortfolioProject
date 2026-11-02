using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の発火時の補正と、段ごとの命中通知を提供する。
/// </summary>
internal sealed class PlayerAttackActions {

    /// <summary>
    /// 現在の属性を保持する。
    /// </summary>
    private readonly PlayerElementController _elements;
    /// <summary>
    /// 溜め倍率を保持する。
    /// </summary>
    private readonly PlayerHeavyChargeSettings _charge;
    /// <summary>
    /// 基準Damageを保持する。
    /// </summary>
    private readonly PlayerDamageSettings _damage;
    /// <summary>
    /// スキルへの命中通知先を保持する。
    /// </summary>
    private readonly PlayerSkills _skills;
    /// <summary>
    /// 命中演出の送り先を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _events;
    /// <summary>
    /// 通し番号の取得元を保持する。
    /// </summary>
    private readonly Func<int> _serial;

    /// <summary>
    /// 攻撃速度を取得する。
    /// </summary>
    /// <returns>Timelineの進行倍率</returns>
    public float AttackSpeed => _elements.Current.AttackSpeed;
    /// <summary>
    /// 一時的な攻撃速度の補正倍率を取得する。
    /// </summary>
    public float SpeedMultiplier => _skills.AttackSpeedMultiplier;

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerAttackActionsへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerAttackActions(Builder builder) {

        PlayerElementController elements = builder.Elements;
        PlayerHeavyChargeSettings charge = builder.Charge;
        PlayerDamageSettings damage = builder.Damage;
        PlayerSkills skills = builder.Skills;
        TimelineEventDispatcher events = builder.Events;
        Func<int> serial = builder.Serial;
        _elements = elements;
        _charge = charge;
        _damage = damage;
        _skills = skills;
        _events = events;
        _serial = serial;

    }

    /// <summary>
    /// 発射時の属性・基準Damage・最大溜め倍率を固定する。
    /// </summary>
    /// <param name = "heavy">強攻撃として扱うか</param>
    /// <returns>CreateSessionの処理結果</returns>
    public AttackSession CreateSession(bool heavy) {

        ElementDefinition element = _elements.Current;
        PlayerSkill skill = _skills.Current(element.Id);
        return new AttackSession.Builder().WithSerial(_serial()).WithElement(element).WithCharge(_charge).WithDamage(_damage).WithDamageMultiplier(skill.DamageMultiplier).Build();

    }
    /// <summary>
    /// 段ごとの受付を通過した命中を、開始属性のスキルへ通知する。
    /// </summary>
    /// <param name="session">開始属性を固定した攻撃情報</param>
    /// <param name = "heavy">強攻撃か</param>
    /// <param name = "target">命中対象</param>
    public void RegisterAttackHit(AttackSession session, bool heavy, Character target) {

        _skills.OnAttackHit(target, session.ElementId, heavy);

    }
    /// <summary>
    /// 開始属性に登録した通常または強攻撃の命中演出を実行する。
    /// </summary>
    /// <param name="session">開始属性を固定した攻撃情報</param>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "effectScale">今回のParticleの拡大倍率</param>
    /// <param name = "attackDirection">発射時に固定したWorld空間の攻撃方向</param>
    /// <param name = "heavy">強攻撃として扱うか</param>
    public void PlayElementHitEffects(AttackSession session, Character target, float effectScale = 1,
        Vector3? attackDirection = null, bool heavy = false) {

        foreach (TimelineEvent hitEvent in heavy ? session.HeavyHitEvents : session.HitEvents) {

            _events.Dispatch(new TimelineDispatch() { TimelineEvent = hitEvent, Target = target, OnFairyHit = null,
                EffectScale = effectScale, AttackDirection = attackDirection });

        }

    }
    /// <summary>
    /// PlayerAttackActionsの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 属性の選択と通常・強Timelineを同期する管理を保持する。
        /// </summary>
        private PlayerElementController? _elements;
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        private PlayerHeavyChargeSettings? _charge;
        /// <summary>
        /// Playerの攻撃Damage設定を保持する。
        /// </summary>
        private PlayerDamageSettings? _damage;
        /// <summary>
        /// 構築に必要なSkillsを保持する。
        /// </summary>
        private PlayerSkills? _skills;
        /// <summary>
        /// 検証するTimelineイベントの一覧を保持する。
        /// </summary>
        private TimelineEventDispatcher? _events;
        /// <summary>
        /// 攻撃の通し番号を取得する関数を保持する。
        /// </summary>
        private Func<int>? _serial;

        /// <summary>
        /// 現在属性と攻撃Timelineを管理する部品を保持する。
        /// </summary>
        internal PlayerElementController Elements => BuilderValidation.Required(_elements, nameof(Elements));
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        internal PlayerHeavyChargeSettings Charge => BuilderValidation.Required(_charge, nameof(Charge));
        /// <summary>
        /// Playerの攻撃Damage設定を取得する。
        /// </summary>
        internal PlayerDamageSettings Damage => BuilderValidation.Required(_damage, nameof(Damage));
        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal PlayerSkills Skills => BuilderValidation.Required(_skills, nameof(Skills));
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        internal TimelineEventDispatcher Events => BuilderValidation.Required(_events, nameof(Events));
        /// <summary>
        /// 攻撃の通し番号を取得する関数を保持する。
        /// </summary>
        internal Func<int> Serial => BuilderValidation.Required(_serial, nameof(Serial));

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
        /// 強攻撃の溜め時間・倍率・演出設定を指定する。
        /// </summary>
        /// <param name = "value">強攻撃の溜め時間・倍率・演出設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithCharge(PlayerHeavyChargeSettings value) {

            _charge = value;
            return this;

        }
        /// <summary>
        /// Playerの攻撃Damage設定を指定する。
        /// </summary>
        /// <param name = "value">Playerの攻撃Damage設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamage(PlayerDamageSettings value) {

            _damage = value;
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
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name = "value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithEvents(TimelineEventDispatcher value) {

            _events = value;
            return this;

        }
        /// <summary>
        /// 攻撃の通し番号を取得する関数を指定する。
        /// </summary>
        /// <param name = "value">攻撃の通し番号を取得する関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithSerial(Func<int> value) {

            _serial = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerAttackActions</returns>
        public PlayerAttackActions Build() {

            List<string> missing = [];
            if (_elements is null) {

                missing.Add(nameof(Elements));

            }

            if (_charge is null) {

                missing.Add(nameof(Charge));

            }

            if (_damage is null) {

                missing.Add(nameof(Damage));

            }

            if (_skills is null) {

                missing.Add(nameof(Skills));

            }

            if (_events is null) {

                missing.Add(nameof(Events));

            }

            if (_serial is null) {

                missing.Add(nameof(Serial));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerAttackActions.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerAttackActions(this);

        }

    }

}

