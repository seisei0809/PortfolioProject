using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の予定数・発射・到着の処理を指揮する攻撃サービス。届く相手の解決とDamageの配分を担当し、飛び方は軌跡の部品へ渡す。
/// </summary>
internal sealed class FairyAttackService {

    /// <summary>
    /// 狙う相手がいない時に飛ばす既定の距離（m）。プレイヤー設定の既定値もこの値を使う。
    /// </summary>
    internal const float DefaultMissDistance = 2.0f;

    /// <summary>
    /// イベントを発火したCharacterを保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// Effectイベントを受けるEffectSpawnerを保持する。
    /// </summary>
    private readonly EffectSpawner? _effects;
    /// <summary>
    /// Fairyイベントを受ける妖精を保持する。
    /// </summary>
    private readonly IReadOnlyList<FairyCompanion> _fairies;
    /// <summary>
    /// 妖精が届く距離の既定値を保持する。高さの差を含む3次元で、相手の被弾形状の最寄り点までを測る。これより遠い対象には途中までしか飛ばず、Damageも与えない。
    /// </summary>
    private readonly float _defaultReach;
    /// <summary>
    /// 狙う相手がいない時に、所有者の正面へ妖精を飛ばす距離を保持する。
    /// </summary>
    private readonly float _missDistance;
    /// <summary>
    /// 所有者が提供する攻撃補正を保持する。
    /// </summary>
    private readonly Func<AttackSession?> _modifiers;
    /// <summary>
    /// 相手へ届いた時のDamage・演出・締めの処理を保持する。
    /// </summary>
    private readonly FairyHitResolver _resolver;

    /// <summary>
    /// 検証済みBuilderの値を、このFairyAttackServiceへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private FairyAttackService(Builder builder) {

        Character owner = builder.Owner;
        ICameraImpulseSink? cameraSink = builder.CameraSink;
        EffectSpawner? effects = builder.Effects;
        IReadOnlyList<FairyCompanion> fairies = builder.Fairies;
        float defaultReach = builder.DefaultReach;
        float missDistance = builder.MissDistance;
        Func<Character, float>? damageMultiplier = builder.DamageMultiplier;
        Action<TimelineEvent, Character?, float, Vector3>? dispatchFinal = builder.DispatchFinal;
        Func<AttackSession?>? modifiers = builder.Modifiers;
        _owner = owner ?? throw new ArgumentNullException(nameof(owner), "参照にはnullを指定できません。");
        _effects = effects;
        _fairies = fairies ?? throw new ArgumentNullException(nameof(fairies), "参照にはnullを指定できません。");
        if (!(defaultReach > 0.0f)) {

            throw new ArgumentOutOfRangeException(nameof(defaultReach), "指定された値が許容範囲外です。");

        }

        _defaultReach = defaultReach;
        _missDistance = missDistance;
        _modifiers = modifiers ?? (() => null);
        _resolver = new FairyHitResolver() {
            Owner = owner,
            CameraSink = cameraSink,
            Effects = effects,
            DamageMultiplier = damageMultiplier,
            DispatchFinal = dispatchFinal ?? throw new ArgumentNullException(nameof(dispatchFinal), "参照にはnullを指定できません。")
        };

    }

    /// <summary>
    /// 発射指示を受け取れる妖精を選び、軌跡の部品で順に飛ばす。届かない相手には届く距離までだけ飛ばし、Damageを与えない。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "trajectory">この発射の軌跡（直線・横薙ぎなど）</param>
    internal void Send(FairyTimelineEvent timelineEvent, TimelineEventContext context, IFairyTrajectory trajectory) {

        AttackSession? modifiers = context.Session ?? _modifiers();
        FairyAim aim = ResolveAim(timelineEvent, context.Target, modifiers);
        float baseDamage = ResolveBaseDamage(timelineEvent, modifiers);
        List<FairyCompanion> selected = SelectStrikeRecipients(timelineEvent);
        FairyVolley volley = CreateVolley(timelineEvent, context, modifiers, aim, baseDamage);
        if (selected.Count > 0) {

            _owner.Sounds?.Play("fairy_shot", _owner.AimPoint);

        }
        for (int index = 0; index < selected.Count; ++index) {

            IFairyFlight flight = trajectory.CreateFlight(volley, index, selected.Count);
            selected[index].Strike(new FairyStrike() { DelaySeconds = index * timelineEvent.Interval, Flight = flight });

        }

    }

    /// <summary>
    /// 届く距離と対象を決め、狙う位置と攻撃方向を求める。届かない相手には届く距離の先までを狙う。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "target">今回の攻撃の相手</param>
    /// <param name = "modifiers">発射時に固定した攻撃補正（なければnull）</param>
    /// <returns>狙いの結果</returns>
    private FairyAim ResolveAim(FairyTimelineEvent timelineEvent, Character? target, AttackSession? modifiers) {

        // 届く距離はイベントが持っていればそれを、なければ属性、それもなければ既定値を使う。
        float reach = timelineEvent.Reach > 0.0f ? timelineEvent.Reach : modifiers is { AimRange: > 0.0f } ? modifiers.AimRange : _defaultReach;
        Character? reachable = target;
        // 対象がいなければ所有者の正面へ飛ばし、空振りでも動きが見えるようにする。
        Vector3 point = _owner.AimPoint + _owner.Forward * _missDistance;
        if (target is not null) {

            // 高さの差も含めた3次元距離で、被弾形状の最寄り点までを測る。空中の高い位置からは水平で近くても届かない。
            Vector3 toTarget = target.AimPoint - _owner.AimPoint;
            if (target.DistanceToHurtShape(_owner.AimPoint) > reach && toTarget.LengthSquared() > float.Epsilon) {

                point = _owner.AimPoint + Vector3.Normalize(toTarget) * reach;
                reachable = null;

            }

        }

        // 到達までにPlayerが回避・旋回しても、命中演出には発射時の攻撃方向を残す。
        Vector3 attackDirection = GameMath.Flat((reachable?.AimPoint ?? point) - _owner.AimPoint);
        if (attackDirection.LengthSquared() <= float.Epsilon) {

            attackDirection = _owner.Forward;

        }

        // 見た目の軌道と箱を分離し、箱の中心と向きは発射時に固定する。
        Vector3 hitCenter = reachable?.AimPoint ?? point;
        Vector3 direction = Vector3.Normalize(attackDirection);
        float yaw = GameMath.YawDegreesOf(direction);
        return new FairyAim(point, reachable, attackDirection, hitCenter, yaw);

    }
    /// <summary>
    /// 妖精1体あたりの基準Damageを、予定の発射数で配分して求める。帰還待ちの妖精の分は上乗せしない。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "modifiers">発射時に固定した攻撃補正（なければnull）</param>
    /// <returns>属性の倍率を掛けた基準Damage</returns>
    private float ResolveBaseDamage(FairyTimelineEvent timelineEvent, AttackSession? modifiers) {

        if (modifiers is null && !string.IsNullOrEmpty(timelineEvent.DamageKey)) {

            throw new InvalidDataException($"このキャラクターでは妖精のdamageKeyを解決できません: {timelineEvent.DamageKey}");

        }

        float baseDamage = modifiers?.ResolveFairyDamage(timelineEvent.DamageKey, PlannedCount(timelineEvent)) ?? timelineEvent.Damage;

        // 属性の攻撃倍率は、妖精の予定数で配分した後の基準Damageに掛ける。
        float elementScale = modifiers?.ElementAttackScale ?? 1.0f;
        return baseDamage * elementScale;

    }
    /// <summary>
    /// このイベントが指定した妖精の予定数を求める。現在の飛行状態で配分を変えない。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <returns>発射の予定数</returns>
    private int PlannedCount(FairyTimelineEvent timelineEvent) {

        int plannedCount = timelineEvent.Fairies.Count > 0 ? timelineEvent.Fairies.Count : _fairies.Count;
        if (timelineEvent.Count > 0) {

            plannedCount = Math.Min(timelineEvent.Count, plannedCount);

        }

        return plannedCount;

    }
    /// <summary>
    /// 発射できる妖精を番号順に選ぶ。イベントが指定した番号があればその順にする。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <returns>今回飛ばす妖精の一覧</returns>
    private List<FairyCompanion> SelectStrikeRecipients(FairyTimelineEvent timelineEvent) {

        IEnumerable<FairyCompanion> candidates = timelineEvent.Fairies.Count == 0 ? _fairies.OrderBy(fairy => fairy.Slot) : timelineEvent.Fairies.SelectMany(slot => _fairies.Where(fairy => fairy.Slot == slot));
        candidates = candidates.Where(fairy => fairy.CanAcceptStrike);
        return [..timelineEvent.Count > 0 ? candidates.Take(timelineEvent.Count) : candidates];

    }
    /// <summary>
    /// 1回の発射で妖精が共有する命中情報と軌跡の値をまとめる。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "context">実行情報</param>
    /// <param name = "modifiers">発射時に固定した攻撃補正（なければnull）</param>
    /// <param name = "aim">狙いの結果</param>
    /// <param name = "baseDamage">妖精1体あたりの基準Damage</param>
    /// <returns>発射1回の共有値</returns>
    private FairyVolley CreateVolley(FairyTimelineEvent timelineEvent, TimelineEventContext context,
        AttackSession? modifiers, FairyAim aim, float baseDamage) {

        // 相手と位置は到着のたびに入れ替えるので、ここでは空の値にしておく。
        FairyHit template = new() {
            TimelineEvent = timelineEvent,
            Target = null,
            Position = Vector3.Zero,
            IsLast = false,
            OnFairyHit = context.OnFairyHit,
            BaseDamage = baseDamage,
            EffectScale = context.EffectScale,
            Impact = context.Impact,
            AttackDirection = aim.AttackDirection,
            Session = modifiers
        };
        return new FairyVolley() {
            Template = template,
            Owner = _owner,
            Target = aim.Target,
            FixedPoint = aim.Point,
            HitCenter = aim.HitCenter,
            HitYaw = aim.Yaw,
            SweepScale = modifiers?.SweepScale ?? 1.0f,
            TrailPath = modifiers?.HeavyTrailEffect ?? string.Empty,
            Effects = _effects,
            Resolver = _resolver
        };

    }

    /// <summary>
    /// FairyAttackServiceの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 所有するCharacterを保持する。
        /// </summary>
        private Character? _owner;
        /// <summary>
        /// Cameraの揺れを受け付ける送り先を保持する。
        /// </summary>
        private ICameraImpulseSink? _cameraSink;
        /// <summary>
        /// 構築に必要なEffectsを保持する。
        /// </summary>
        private EffectSpawner? _effects;
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        private IReadOnlyList<FairyCompanion>? _fairies;
        /// <summary>
        /// DefaultReachを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasDefaultReach;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal Character Owner => BuilderValidation.Required(_owner, nameof(Owner));
        /// <summary>
        /// Cameraの揺れを受け付ける送り先を保持する。
        /// </summary>
        internal ICameraImpulseSink? CameraSink => BuilderValidation.Required(_cameraSink, nameof(CameraSink));
        /// <summary>
        /// Particleを発生させる送り先を保持する。
        /// </summary>
        internal EffectSpawner? Effects => BuilderValidation.Required(_effects, nameof(Effects));
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        internal IReadOnlyList<FairyCompanion> Fairies => BuilderValidation.Required(_fairies, nameof(Fairies));
        /// <summary>
        /// 通常・強攻撃で妖精が届く共通距離を保持する。
        /// </summary>
        internal float DefaultReach { get; private set; }
        /// <summary>
        /// 相手がいないときに正面へ進む距離を保持する。
        /// </summary>
        internal float MissDistance { get; private set; } = DefaultMissDistance;
        /// <summary>
        /// スキルから得る対象別のDamage倍率を保持する。
        /// </summary>
        internal Func<Character, float>? DamageMultiplier { get; private set; } = null;
        /// <summary>
        /// 到着時のイベントをTimelineへ配信する関数を保持する。
        /// </summary>
        internal Action<TimelineEvent, Character?, float, Vector3>? DispatchFinal { get; private set; } = null;
        /// <summary>
        /// 発射時に固定する攻撃補正の取得口を保持する。
        /// </summary>
        internal Func<AttackSession?>? Modifiers { get; private set; } = null;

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
        /// Cameraの揺れを受け付ける送り先を指定する。
        /// </summary>
        /// <param name = "value">Cameraの揺れを受け付ける送り先</param>
        /// <returns>このBuilder</returns>
        public Builder WithCameraSink(ICameraImpulseSink? value) {

            _cameraSink = value;
            return this;

        }
        /// <summary>
        /// Particleを発生させる送り先を指定する。
        /// </summary>
        /// <param name = "value">Particleを発生させる送り先</param>
        /// <returns>このBuilder</returns>
        public Builder WithEffects(EffectSpawner? value) {

            _effects = value;
            return this;

        }
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を指定する。
        /// </summary>
        /// <param name = "value">このPlayerを所有者とする妖精の一覧</param>
        /// <returns>このBuilder</returns>
        public Builder WithFairies(IReadOnlyList<FairyCompanion> value) {

            _fairies = value;
            return this;

        }
        /// <summary>
        /// 通常・強攻撃で妖精が届く共通距離を指定する。
        /// </summary>
        /// <param name = "value">通常・強攻撃で妖精が届く共通距離</param>
        /// <returns>このBuilder</returns>
        public Builder WithDefaultReach(float value) {

            DefaultReach = value;
            _hasDefaultReach = true;
            return this;

        }
        /// <summary>
        /// 相手がいないときに正面へ進む距離を指定する。
        /// </summary>
        /// <param name = "value">相手がいないときに正面へ進む距離</param>
        /// <returns>このBuilder</returns>
        public Builder WithMissDistance(float value) {

            MissDistance = value;
            return this;

        }
        /// <summary>
        /// スキルから得る対象別のDamage倍率を指定する。
        /// </summary>
        /// <param name = "value">スキルから得る対象別のDamage倍率</param>
        /// <returns>このBuilder</returns>
        public Builder WithDamageMultiplier(Func<Character, float>? value) {

            DamageMultiplier = value;
            return this;

        }
        /// <summary>
        /// 到着時のイベントをTimelineへ配信する関数を指定する。
        /// </summary>
        /// <param name = "value">到着時のイベントをTimelineへ配信する関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithDispatchFinal(Action<TimelineEvent, Character?, float, Vector3>? value) {

            DispatchFinal = value;
            return this;

        }
        /// <summary>
        /// 発射時に固定する攻撃補正の取得口を指定する。
        /// </summary>
        /// <param name = "value">発射時に固定する攻撃補正の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithModifiers(Func<AttackSession?>? value) {

            Modifiers = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのFairyAttackService</returns>
        public FairyAttackService Build() {

            List<string> missing = [];
            if (_owner is null) {

                missing.Add(nameof(Owner));

            }

            if (_fairies is null) {

                missing.Add(nameof(Fairies));

            }

            if (!_hasDefaultReach) {

                missing.Add(nameof(DefaultReach));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("FairyAttackService.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new FairyAttackService(this);

        }

    }

    /// <summary>
    /// 発射1回の狙いの結果。届かない時は届く距離の先の位置を指す。
    /// </summary>
    /// <param name = "Point">狙う位置</param>
    /// <param name = "Target">届く相手（届かなければnull）</param>
    /// <param name = "AttackDirection">発射時の攻撃方向</param>
    /// <param name = "HitCenter">箱を置く中心</param>
    /// <param name = "Yaw">箱の向き（Y回転、度）</param>
    private readonly record struct FairyAim(Vector3 Point, Character? Target, Vector3 AttackDirection, Vector3 HitCenter, float Yaw);

}
