namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃1回の属性・溜め倍率・通し番号を固定する。遅延命中にも同じ値を渡す。
/// </summary>
internal sealed class AttackSession {

    /// <summary>
    /// Profileから複写したDamage表を保持する。
    /// </summary>
    private readonly IReadOnlyDictionary<string, float> _damage;

    /// <summary>
    /// 射程を取得する。
    /// </summary>
    public float FairyReach { get; }
    /// <summary>
    /// 属性Damage倍率を取得する。
    /// </summary>
    public float ElementAttackScale { get; }
    /// <summary>
    /// 爪の拡大倍率を取得する。
    /// </summary>
    public float SweepScale { get; }
    /// <summary>
    /// 爪Effectの参照を取得する。
    /// </summary>
    public string HeavyTrailEffect { get; }

    /// <summary>
    /// 攻撃開始時の属性idを取得する。
    /// </summary>
    internal string ElementId { get; }
    /// <summary>
    /// 開始属性の通常命中イベントを取得する。
    /// </summary>
    internal IReadOnlyList<TimelineEvent> HitEvents { get; }
    /// <summary>
    /// 開始属性の強命中イベントを取得する。
    /// </summary>
    internal IReadOnlyList<TimelineEvent> HeavyHitEvents { get; }
    /// <summary>
    /// 開始属性のスキルから対象ごとの追加倍率を求める処理を取得する。
    /// </summary>
    internal Func<Character, float> DamageMultiplier { get; }
    /// <summary>
    /// 開始属性の溜め中Effectを取得する。
    /// </summary>
    internal string HeavyChargeEffect { get; }
    /// <summary>
    /// 開始属性の満タンEffectを取得する。
    /// </summary>
    internal string HeavyChargeFullEffect { get; }
    /// <summary>
    /// 攻撃の通し番号を取得する。
    /// </summary>
    internal int Serial { get; }
    /// <summary>
    /// 最大溜めで解放したかを取得する。
    /// </summary>
    internal bool IsFull { get; }
    /// <summary>
    /// 演出倍率を取得する。
    /// </summary>
    internal float EffectScale { get; }
    /// <summary>
    /// 衝撃倍率を取得する。
    /// </summary>
    internal ImpactScale? Impact { get; }
    /// <summary>
    /// 開始属性の強攻撃満タンまでの秒数を取得する。
    /// </summary>
    internal float HeavyChargeFullSeconds { get; }

    /// <summary>
    /// 固定した合計Damageを予定発射数で等分する。
    /// </summary>
    /// <param name = "damageKey">Damage参照キー</param>
    /// <param name = "plannedCount">予定発射数</param>
    /// <returns>1体分の基準Damage</returns>
    public float ResolveFairyDamage(string damageKey, int plannedCount) {

        if (!_damage.TryGetValue(damageKey, out float total)) {

            throw new InvalidDataException($"Unknown attack damageKey: {damageKey}");

        }

        return plannedCount > 0 ? total / plannedCount : 0;

    }

    /// <summary>
    /// 開始時の属性と命中情報を保ち、溜めの解放結果だけを確定する。
    /// </summary>
    /// <param name="full">最大溜めならtrue</param>
    /// <param name="charge">検証済みの共通溜め倍率</param>
    /// <returns>解放結果を持つ新しいSession</returns>
    internal AttackSession WithFullCharge(bool full, PlayerHeavyChargeSettings charge) => new(this, full, charge);

    /// <summary>
    /// 元の攻撃を複写し、最大溜めの倍率だけを切り替える。
    /// </summary>
    /// <param name="source">開始時のSession</param>
    /// <param name="full">最大溜めならtrue</param>
    /// <param name="charge">検証済みの共通溜め倍率</param>
    private AttackSession(AttackSession source, bool full, PlayerHeavyChargeSettings charge) {

        Serial = source.Serial;
        ElementId = source.ElementId;
        FairyReach = source.FairyReach;
        HeavyChargeFullSeconds = source.HeavyChargeFullSeconds;
        ElementAttackScale = source.ElementAttackScale;
        HeavyTrailEffect = source.HeavyTrailEffect;
        HeavyChargeEffect = source.HeavyChargeEffect;
        HeavyChargeFullEffect = source.HeavyChargeFullEffect;
        HitEvents = source.HitEvents;
        HeavyHitEvents = source.HeavyHitEvents;
        DamageMultiplier = source.DamageMultiplier;
        _damage = source._damage;
        IsFull = full;
        SweepScale = full ? charge.SweepScale : 1;
        EffectScale = full ? charge.EffectScale : 1;
        Impact = full ? charge.Impact : null;

    }
    /// <summary>
    /// 検証済みBuilderの値を、このAttackSessionへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private AttackSession(Builder builder) {

        int serial = builder.Serial;
        ElementDefinition element = builder.Element;
        PlayerHeavyChargeSettings charge = builder.Charge;
        PlayerDamageSettings damage = builder.Damage;
        bool full = builder.Full;
        Serial = serial;
        ElementId = element.Id;
        HitEvents = Array.AsReadOnly(element.HitEvents.ToArray());
        HeavyHitEvents = Array.AsReadOnly(element.HeavyHitEvents.ToArray());
        DamageMultiplier = builder.DamageMultiplier;
        HeavyChargeEffect = element.HeavyChargeEffect;
        HeavyChargeFullEffect = element.HeavyChargeFullEffect;
        IsFull = full;
        FairyReach = element.FairyReach ?? element.AimRange;
        HeavyChargeFullSeconds = element.HeavyChargeFullSeconds ?? charge.FullSeconds;
        ElementAttackScale = element.DamageScale;
        HeavyTrailEffect = element.HeavyTrailEffect;
        SweepScale = full ? charge.SweepScale : 1;
        EffectScale = full ? charge.EffectScale : 1;
        Impact = full ? charge.Impact : null;
        _damage = damage.Attacks.ToDictionary(pair => pair.Key, pair => pair.Value.Total);

    }

    /// <summary>
    /// AttackSessionの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Serialを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasSerial;
        /// <summary>
        /// 開始時点の属性設定の取得口を保持する。
        /// </summary>
        private ElementDefinition? _element;
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        private PlayerHeavyChargeSettings? _charge;
        /// <summary>
        /// Profileに置いた共通Damageの参照表を保持する。
        /// </summary>
        private PlayerDamageSettings? _damage;
        /// <summary>
        /// Fullを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasFull;
        /// <summary>
        /// 開始属性のスキルの追加倍率の取得口を保持する。
        /// </summary>
        private Func<Character, float>? _damageMultiplier;

        /// <summary>
        /// 攻撃の通し番号を取得する関数を保持する。
        /// </summary>
        internal int Serial { get; private set; }
        /// <summary>
        /// 開始時点の属性設定の取得口を保持する。
        /// </summary>
        internal ElementDefinition Element => _element!;
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        internal PlayerHeavyChargeSettings Charge => _charge!;
        /// <summary>
        /// Profileに置いた共通Damageの参照表を保持する。
        /// </summary>
        internal PlayerDamageSettings Damage => _damage!;
        /// <summary>
        /// Fullとして使用する構築値を保持する。
        /// </summary>
        internal bool Full { get; private set; }
        /// <summary>
        /// 開始属性のスキルの追加倍率の取得口を取得する。
        /// </summary>
        internal Func<Character, float> DamageMultiplier => _damageMultiplier!;

        /// <summary>
        /// 攻撃の通し番号を取得する関数を指定する。
        /// </summary>
        /// <param name = "value">攻撃の通し番号を取得する関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithSerial(int value) {

            Serial = value;
            _hasSerial = true;
            return this;

        }
        /// <summary>
        /// 開始時点の属性設定の取得口を指定する。
        /// </summary>
        /// <param name = "value">開始時点の属性設定の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithElement(ElementDefinition value) {

            _element = value;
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
        /// Profileに置いた共通Damageの参照表を指定する。
        /// </summary>
        /// <param name = "value">Profileに置いた共通Damageの参照表</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamage(PlayerDamageSettings value) {

            _damage = value;
            return this;

        }
        /// <summary>
        /// Fullとして使用する構築値を指定する。
        /// </summary>
        /// <param name = "value">Fullとして使用する構築値</param>
        /// <returns>このBuilder</returns>
        public Builder WithFull(bool value) {

            Full = value;
            _hasFull = true;
            return this;

        }
        /// <summary>
        /// 開始属性のスキルの追加倍率の取得口を指定する。
        /// </summary>
        /// <param name="value">対象ごとの追加倍率を求める処理</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamageMultiplier(Func<Character, float> value) {

            _damageMultiplier = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのAttackSession</returns>
        public AttackSession Build() {

            List<string> missing = [];
            if (!_hasSerial) {

                missing.Add(nameof(Serial));

            }

            if (_element is null) {

                missing.Add(nameof(Element));

            }

            if (_charge is null) {

                missing.Add(nameof(Charge));

            }

            if (_damage is null) {

                missing.Add(nameof(Damage));

            }

            if (!_hasFull) {

                missing.Add(nameof(Full));

            }

            if (_damageMultiplier is null) {

                missing.Add(nameof(DamageMultiplier));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("AttackSession.Builder missing: " + string.Join(", ", missing));

            }

            return new AttackSession(this);

        }

    }

}

