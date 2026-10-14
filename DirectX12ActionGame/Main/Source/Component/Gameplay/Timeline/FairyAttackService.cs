using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の予定数・発射・Sweep接触・到着通知を処理する汎用の攻撃サービス。
/// </summary>
internal sealed class FairyAttackService {

    /// <summary>
    /// イベントを発火したCharacterを保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// Cameraイベントを受けるCamera Rigを保持する。
    /// </summary>
    private readonly PlayerCameraRig? _cameraRig;
    /// <summary>
    /// Effectイベントを受けるEffectSpawnerを保持する。
    /// </summary>
    private readonly EffectSpawner? _effects;
    /// <summary>
    /// Fairyイベントを受ける妖精を保持する。
    /// </summary>
    private readonly IReadOnlyList<FairyCompanion> _fairies;
    /// <summary>
    /// 妖精が届く水平距離の既定値を保持する。これより遠い対象には途中までしか飛ばず、Damageも与えない。
    /// </summary>
    private readonly float _fairyReach;
    /// <summary>
    /// 狙う相手がいない時に、所有者の正面へ妖精を飛ばす距離を保持する。
    /// </summary>
    private readonly float _missDistance;
    /// <summary>
    /// 妖精のDamageに掛ける倍率を、当たった相手から求める処理を保持する。nullなら常に1。
    /// </summary>
    private readonly Func<Character, float>? _damageMultiplier;
    /// <summary>
    /// 所有者が提供する攻撃補正を保持する。
    /// </summary>
    private readonly Func<AttackSession?> _modifiers;
    /// <summary>
    /// 締めイベントの実行を保持する。
    /// </summary>
    private readonly Action<TimelineEvent, Character?, float, Vector3> _dispatchFinal;

    /// <summary>
    /// 手元にいる妖精を選んで順に飛ばす。届かない相手には届く距離までだけ飛ばし、Damageを与えない。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "sweep">Strategyが選んだ軌跡設定。直線はnull。</param>
    internal void Send(FairyTimelineEvent timelineEvent, TimelineEventContext context, FairySweepSettings? sweep) {

        AttackSession? modifiers = context.Session ?? _modifiers();
        Character? target = context.Target;
        Func<Character, Vector3, bool>? onFairyHit = context.OnFairyHit;
        float effectScale = context.EffectScale;
        ImpactScale impact = context.Impact;
        // 対象がいなければ所有者の正面へ飛ばし、空振りでも動きが見えるようにする。
        // 届く距離はイベントが持っていればそれを、なければ既定値を使う。
        float reach = timelineEvent.Reach > 0.0f ? timelineEvent.Reach : modifiers is { FairyReach: > 0.0f } ? modifiers.FairyReach : _fairyReach;
        float elementScale = modifiers?.ElementAttackScale ?? 1.0f;
        Character? reachable = target;
        Vector3 point = _owner.AimPoint + _owner.Forward * _missDistance;
        if (target is not null) {

            Vector3 toTarget = target.AimPoint - _owner.AimPoint;
            Vector3 flat = new(toTarget.X, 0.0f, toTarget.Z);
            if (flat.Length() > reach) {

                point = _owner.AimPoint + Vector3.Normalize(flat) * reach;
                reachable = null;

            }

        }

        // 到達までにPlayerが回避・旋回しても、命中演出には発射時の攻撃方向を残す。
        Vector3 attackDirection = (reachable?.AimPoint ?? point) - _owner.AimPoint;
        attackDirection.Y = 0.0f;
        if (attackDirection.LengthSquared() <= float.Epsilon) {

            attackDirection = _owner.Forward;

        }

        IEnumerable<FairyCompanion> candidates = timelineEvent.Fairies.Length == 0 ? _fairies.OrderBy(fairy => fairy.Slot) : timelineEvent.Fairies.SelectMany(slot => _fairies.Where(fairy => fairy.Slot == slot));
        // 帰還待ちで発射できない妖精の分を、ほかの妖精へ上乗せしない。倍率と1体分は発射時に確定する。
        int plannedCount = timelineEvent.Fairies.Length > 0 ? timelineEvent.Fairies.Length : _fairies.Count;
        if (timelineEvent.Count > 0) {

            plannedCount = Math.Min(timelineEvent.Count, plannedCount);

        }

        float baseDamage = modifiers?.ResolveFairyDamage(timelineEvent.DamageKey, plannedCount) ?? timelineEvent.Damage;
        if (modifiers is null && !string.IsNullOrEmpty(timelineEvent.DamageKey)) {

            throw new InvalidDataException($"This character does not resolve fairy damageKey: {timelineEvent.DamageKey}");

        }

        baseDamage *= elementScale;
        candidates = candidates.Where(fairy => fairy.IsAvailable);
        List<FairyCompanion> selected = [..timelineEvent.Count > 0 ? candidates.Take(timelineEvent.Count) : candidates];
        Vector3 launch = new(timelineEvent.Launch[0], timelineEvent.Launch[1], timelineEvent.Launch[2]);
        Vector3 approach = new(timelineEvent.Approach[0], timelineEvent.Approach[1], timelineEvent.Approach[2]);
        // 満タンの薙ぎは左右の幅と爪の間隔を広げる。共有TimelineとDamageは変更しない。
        if (sweep is not null && modifiers is { SweepScale: not 1.0f }) {

            float sweepScale = modifiers.SweepScale;
            sweep = new FairySweepSettings {

                Radius = sweep.Radius * sweepScale,
                HitRadius = sweep.HitRadius,
                Degrees = sweep.Degrees,
                EntrySeconds = sweep.EntrySeconds,
                Seconds = sweep.Seconds,
                Spacing = sweep.Spacing * sweepScale

            };

        }

        // 扇の角度は中央の妖精を0度にして左右対称に振り分ける。
        for (int index = 0; index < selected.Count; ++index) {

            float fan = (index - (selected.Count - 1) * 0.5f) * timelineEvent.Fan;
            bool isLast = index == selected.Count - 1;
            NativeParticleEffect? trail = null;
            string trailPath = modifiers?.HeavyTrailEffect ?? string.Empty;
            bool hitResolved = false;
            Action<Vector3, Vector3>? onSweepMove = sweep is not null ? (previous, position) => {

                // 爪は帰還する妖精から切り離し、軌跡を残して自動終了フェードする。
                if (!string.IsNullOrWhiteSpace(trailPath)) {

                    trail ??= _effects?.Spawn(effect: trailPath, position: position, scale: effectScale, owner: _owner);

                }

                if (trail is not null) {

                    _effects?.Move(trail, position);

                }

                // 残った帯や帰還では判定せず、爪の先端がこのFrameに通った区間だけを判定する。
                // 妖精1体につき最初に触れた1人だけに使い、無敵で避けた相手にも再命中しない。
                if (!hitResolved && FindSweepTarget(previous, position, sweep.HitRadius * effectScale, reach, out float fraction)is Character touched) {

                    hitResolved = true;
                    OnFairyArrived(new FairyHit() { TimelineEvent = timelineEvent, Target = touched, Position = Vector3.Lerp(previous, position, fraction), IsLast = isLast, OnFairyHit = onFairyHit, BaseDamage = baseDamage, EffectScale = effectScale, Impact = impact, AttackDirection = attackDirection, Session = modifiers });

                }

            } : null;
            selected[index].Strike(new FairyStrike() { Target = reachable, FixedPoint = point, Launch = launch, Approach = approach, FanDegrees = fan, DelaySeconds = index * timelineEvent.Interval, ArriveSeconds = timelineEvent.Arrive, OnArrive = sweep is null ? fairy => OnFairyArrived(new FairyHit() { TimelineEvent = timelineEvent, Target = reachable, Position = fairy.Position, IsLast = isLast, OnFairyHit = onFairyHit, BaseDamage = baseDamage, EffectScale = effectScale, Impact = impact, AttackDirection = attackDirection, Session = modifiers }) : null, Sweep = sweep, SweepLane = (index - (selected.Count - 1) * 0.5f) * (sweep?.Spacing ?? 0.0f), OnSweepMove = onSweepMove });

        }

    }

    /// <summary>
    /// 検証済みBuilderの値を、このFairyAttackServiceへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private FairyAttackService(Builder builder) {

        Character owner = builder.Owner;
        PlayerCameraRig? cameraRig = builder.CameraRig;
        EffectSpawner? effects = builder.Effects;
        IReadOnlyList<FairyCompanion> fairies = builder.Fairies;
        float fairyReach = builder.FairyReach;
        float missDistance = builder.MissDistance;
        Func<Character, float>? damageMultiplier = builder.DamageMultiplier;
        Action<TimelineEvent, Character?, float, Vector3>? dispatchFinal = builder.DispatchFinal;
        Func<AttackSession?>? modifiers = builder.Modifiers;
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
        _cameraRig = cameraRig;
        _effects = effects;
        _fairies = fairies ?? throw new ArgumentNullException(nameof(fairies));
        if (!(fairyReach > 0.0f)) {

            throw new ArgumentOutOfRangeException(nameof(fairyReach));

        }

        _fairyReach = fairyReach;
        _missDistance = missDistance;
        _damageMultiplier = damageMultiplier;
        _modifiers = modifiers ?? (() => null);
        _dispatchFinal = dispatchFinal ?? throw new ArgumentNullException(nameof(dispatchFinal));

    }
    /// <summary>
    /// 妖精の命中位置へ攻撃方向に合わせたParticleを配置する。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "position">World空間の発生位置</param>
    /// <param name = "effectScale">今回のParticleの拡大倍率</param>
    /// <param name = "attackDirection">発射時に固定したWorld空間の攻撃方向</param>
    private void PlayFairyHitEffect(FairyTimelineEvent timelineEvent, Vector3 position, float effectScale, Vector3 attackDirection) {

        if (!string.IsNullOrWhiteSpace(timelineEvent.Effect)) {

            _effects?.Spawn(effect: timelineEvent.Effect, position: position, scale: effectScale, timeScale: 1.0f, owner: _owner, rotation: TimelineEffectPlacement.Rotation(timelineEvent, attackDirection));

        }

    }
    /// <summary>
    /// 爪の線分へ最初に触れた有効な敵を選ぶ。Lock-onの有無で接触判定を変えない。
    /// </summary>
    /// <param name = "from">掃引区間の始点のWorld座標</param>
    /// <param name = "to">掃引区間の終点のWorld座標</param>
    /// <param name = "radius">掃引する球の半径</param>
    /// <param name = "reach">発射元から接触を許可する最大距離</param>
    /// <param name = "fraction">区間内で最初に交差した割合の出力先</param>
    /// <returns>最初に触れた敵。いなければnull</returns>
    private Character? FindSweepTarget(Vector3 from, Vector3 to, float radius, float reach, out float fraction) {

        Character? nearest = null;
        fraction = float.PositiveInfinity;
        foreach (Character candidate in CombatRegistry.For(_owner.Scene).Characters) {

            if (!candidate.IsRuntimeReady || !candidate.IsAlive || candidate.Team == _owner.Team) {

                continue;

            }

            Vector3 distance = candidate.AimPoint - _owner.AimPoint;
            distance.Y = 0.0f;
            if (distance.LengthSquared() > reach * reach || !candidate.TryIntersectHurtbox(from, to, radius, out float contact) || contact >= fraction) {

                continue;

            }

            nearest = candidate;
            fraction = contact;

        }

        return nearest;

    }
    /// <summary>
    /// 最初の有効接触へDamageを適用し、命中演出と最後の妖精の通知を送る。
    /// </summary>
    /// <param name = "request">呼び出し時に固定した実行情報</param>
    private void OnFairyArrived(FairyHit request) {

        FairyTimelineEvent timelineEvent = request.TimelineEvent;
        Character? target = request.Target;
        Vector3 position = request.Position;
        bool isLast = request.IsLast;
        Func<Character, Vector3, bool>? onFairyHit = request.OnFairyHit;
        float baseDamage = request.BaseDamage;
        float effectScale = request.EffectScale;
        ImpactScale impact = request.Impact;
        Vector3 attackDirection = request.AttackDirection;
        if (target is null || baseDamage <= 0.0f || !target.CanReceiveDamage) {

            return;

        }

        float skillScale = request.Session is AttackSession session ? session.DamageMultiplier(target) : _damageMultiplier?.Invoke(target) ?? 1.0f;
        float damage = baseDamage * impact.Damage * skillScale;
        if (!DamageApplicator.Apply(source: _owner, target: target, damage: damage, knockback: Vector3.Zero, hitStop: timelineEvent.HitStop * impact.HitStop, stagger: timelineEvent.Stagger * impact.Stagger)) {

            return;

        }

        // Damageと加点を処理してから演出だけをまとめる。後続の妖精のDamageは捨てない。
        if (onFairyHit?.Invoke(target, attackDirection) == false) {

            return;

        }

        PlayFairyHitEffect(timelineEvent: timelineEvent, position: timelineEvent.Sweep is not null ? target.AimPoint : position, effectScale: effectScale, attackDirection: attackDirection);
        if (timelineEvent.Shake > 0.0f) {

            _cameraRig?.Play(timelineEvent);

        }

        // 締めの演出は、相手へ届いた時だけ最後の妖精の到達に合わせて出す。
        if (isLast && target is not null) {

            foreach (TimelineEvent finalEvent in timelineEvent.FinalEvents) {

                _dispatchFinal(finalEvent, target, effectScale, attackDirection);

            }

        }

    }

    /// <summary>
    /// FairyAttackServiceの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 行動を所有するCharacterまたはStateのLifecycleを保持する。
        /// </summary>
        private Character? _owner;
        /// <summary>
        /// Cameraの揺れを受け付ける送り先を保持する。
        /// </summary>
        private PlayerCameraRig? _cameraRig;
        /// <summary>
        /// 構築に必要なEffectsを保持する。
        /// </summary>
        private EffectSpawner? _effects;
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        private IReadOnlyList<FairyCompanion>? _fairies;
        /// <summary>
        /// FairyReachを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasFairyReach;

        /// <summary>
        /// 行動と描画の基準となる所有者を保持する。
        /// </summary>
        internal Character Owner => _owner!;
        /// <summary>
        /// Cameraの揺れを受け付ける送り先を保持する。
        /// </summary>
        internal PlayerCameraRig? CameraRig => _cameraRig!;
        /// <summary>
        /// Particleを発生させる送り先を保持する。
        /// </summary>
        internal EffectSpawner? Effects => _effects!;
        /// <summary>
        /// このPlayerを所有者とする妖精の一覧を保持する。
        /// </summary>
        internal IReadOnlyList<FairyCompanion> Fairies => _fairies!;
        /// <summary>
        /// 通常・強攻撃で妖精が届く共通距離を保持する。
        /// </summary>
        internal float FairyReach { get; private set; }
        /// <summary>
        /// 相手がいないときに正面へ進む距離を保持する。
        /// </summary>
        internal float MissDistance { get; private set; } = 2.0f;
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
        public Builder WithCameraRig(PlayerCameraRig? value) {

            _cameraRig = value;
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
        public Builder WithFairyReach(float value) {

            FairyReach = value;
            _hasFairyReach = true;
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

            if (!_hasFairyReach) {

                missing.Add(nameof(FairyReach));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("FairyAttackService.Builder missing: " + string.Join(", ", missing));

            }

            return new FairyAttackService(this);

        }

    }

}
