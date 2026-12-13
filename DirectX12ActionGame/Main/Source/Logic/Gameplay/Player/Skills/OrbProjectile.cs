using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルから委譲される独立したOrbProjectileの状態と見た目。
/// </summary>
internal sealed class OrbProjectile {

    /// <summary>
    /// この部品の型付き設定を保持する。
    /// </summary>
    private readonly OrbSkillSettings _settings;
    /// <summary>
    /// スキルを使うPlayerを保持する。
    /// </summary>
    private readonly PlayerSkillContext _owner;
    /// <summary>
    /// 蒼球の玉の見た目を保持する。芯・殻・渦の複数の層を同じ位置に重ねて、大きな塊に見せる。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _orbLayers;
    /// <summary>
    /// 飛んでいる玉の現在位置を保持する。
    /// </summary>
    private Vector3 _orbPosition;
    /// <summary>
    /// 飛んでいる玉の進む向きを保持する。
    /// </summary>
    private Vector3 _orbDirection;
    /// <summary>
    /// 飛んでいる玉が進んだ距離を保持する。
    /// </summary>
    private float _orbTravelled;
    /// <summary>
    /// 玉が飛んでいるかを保持する。
    /// </summary>
    private bool _orbFlying;
    /// <summary>
    /// 玉の溜めた割合（0〜1、1で最大）を保持する。
    /// </summary>
    private float _orbCharge;
    /// <summary>
    /// 玉の大きさの倍率を保持する。
    /// </summary>
    private float _orbScale = 1.0f;
    /// <summary>
    /// 飛行中の球Triggerを保持する。
    /// </summary>
    private CombatColliderLease? _collider;
    /// <summary>
    /// 通常着弾のParticleから読み取った最大軌道半径を保持する。
    /// </summary>
    private readonly float _impactRadius;
    /// <summary>
    /// 最大着弾のParticleから読み取った最大軌道半径を保持する。
    /// </summary>
    private readonly float _fullImpactRadius;

    /// <summary>
    /// 持ち上げている玉の溜めた割合（0〜1、1で最大）を取得する。
    /// </summary>
    internal float OrbCharge => _orbCharge;
    /// <summary>
    /// 玉が飛んでいるかを取得する。
    /// </summary>
    internal bool IsFlying => _orbFlying;
    /// <summary>
    /// 敵を巻き込んで着弾した回数を取得する。
    /// </summary>
    internal int HitSerial { get; private set; }
    /// <summary>
    /// 所有者・設定・解決済みの見た目へ接続する。
    /// </summary>
    /// <param name="owner">スキルが使う実行文脈</param>
    /// <param name="settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name="visuals">配置または解除するVisualの一覧</param>
    internal OrbProjectile(PlayerSkillContext owner, OrbSkillSettings settings, IReadOnlyList<SkillVisual> visuals) {

        _owner = owner;
        _settings = settings;
        _orbLayers = visuals;
        _impactRadius = ParticleImpactRadius.Measure(owner.Combat.Source.AssetStore, settings.ImpactRadiusEffect);
        _fullImpactRadius = ParticleImpactRadius.Measure(owner.Combat.Source.AssetStore, settings.FullImpactRadiusEffect);

    }
    /// <summary>
    /// 溜まった力を使い、頭上に一番小さい玉を出す。
    /// </summary>
    internal void BeginOrbCharge() {

        SetChargeSound(true);

        _orbCharge = 0.0f;
        _orbScale = _settings.ScaleAt(0.0f);
        foreach (SkillVisual layer in _orbLayers) {

            layer.SetScale(_orbScale);
            layer.Show(OrbChargePosition());

        }

    }
    /// <summary>
    /// 溜めた割合に合わせて玉を大きくし、大きさに合わせて持ち上げる。最大に達した瞬間はFullChargeEventsを出す。
    /// </summary>
    /// <param name="ratio">最大値に対する現在値の割合</param>
    internal void UpdateOrbCharge(float ratio) {

        bool reachedFull = ratio >= 1.0f && _orbCharge < 1.0f;
        _orbCharge = Math.Clamp(ratio, 0.0f, 1.0f);
        _orbScale = _settings.ScaleAt(_orbCharge);
        foreach (SkillVisual layer in _orbLayers) {

            layer.SetScale(_orbScale);
            layer.MoveTo(OrbChargePosition());

        }

        if (reachedFull) {

            foreach (TimelineEvent fullEvent in _settings.FullChargeEvents) {

                _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = fullEvent, Target = null });

            }

        }

    }
    /// <summary>
    /// 玉を投げる。投げた瞬間に、相手がいればその狙い位置へ、いなければPlayerの正面へ向きを決め、以後は向きを変えず一直線に飛ぶ。
    /// </summary>
    /// <param name="target">今回の攻撃またはスキルの相手</param>
    internal void ThrowOrb(Character? target) {

        SetChargeSound(false);

        _orbPosition = OrbChargePosition();
        Vector3 aim = target is not null ? target.AimPoint : _owner.Motion.AimPoint + _owner.Motion.Forward * _settings.MaximumDistance;
        _orbDirection = Vector3.Normalize(aim - _orbPosition);
        _orbTravelled = 0.0f;
        _orbFlying = true;
        _collider?.Dispose();
        _collider = _owner.Combat.Source.CombatColliders.Rent(Seisei3DActionGame.Physics.PhysicsShape.Sphere);
        _collider.Trigger.Place(_orbPosition, new Vector3(_settings.Radius * _orbScale * 2.0f));
        _collider.Trigger.SetEnabled(true);
        foreach (SkillVisual layer in _orbLayers) {

            layer.SendFlag("throw");

        }

    }
    /// <summary>
    /// 溜めの途中で止められた時に玉を消す。
    /// </summary>
    internal void CancelOrb() {

        SetChargeSound(false);

        if (!_orbFlying) {

            HideOrb();

        }

    }
    /// <summary>
    /// 経過時間を部品の状態へ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(float deltaSeconds) {

        if (_orbFlying) {

            UpdateOrbFlight(deltaSeconds);

        }

    }
    /// <summary>
    /// 状態と見た目を初期化する。
    /// </summary>
    internal void Reset() {

        SetChargeSound(false);

        _orbFlying = false;
        _orbCharge = 0.0f;
        HideOrb();

    }

    /// <summary>
    /// 長押しの間だけチャージ音を維持する。
    /// </summary>
    /// <param name="held">スキルボタンを押しているか</param>
    internal void SetChargeSound(bool held) => _owner.Combat.Source.Sounds?.SetLoop("skill_blue_charge_loop",
        _owner.Combat.Source, held, _owner.Motion.Position);

    /// <summary>
    /// 玉の見た目の層をすべて消す。
    /// </summary>
    private void HideOrb() {

        _collider?.Dispose();
        _collider = null;
        foreach (SkillVisual layer in _orbLayers) {

            layer.Hide();

        }

    }
    /// <summary>
    /// 玉の大きさから持ち上げる位置を求める。大きくなるほど中心を上げ、頭にめり込まないようにする。
    /// </summary>
    /// <returns>World位置</returns>
    private Vector3 OrbChargePosition() {

        float height = _settings.BaseHeight + _settings.Radius * _orbScale;
        return _owner.Motion.Position + Vector3.UnitY * height;

    }
    /// <summary>
    /// 玉を一直線に進め、敵の被弾形状・地形（壁や床）に触れるか最大距離まで飛んだら命中処理をする。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    private void UpdateOrbFlight(float deltaSeconds) {

        OrbSkillSettings orb = _settings;
        if (_collider is not { IsActive: true }) {

            Reset();
            return;

        }
        Vector3 previous = _orbPosition;
        float step = Math.Min(orb.FlightSpeed * deltaSeconds, Math.Max(0.0f, orb.MaximumDistance - _orbTravelled));
        // 地形に当たる所までで止める。どのステージでも壁を抜けず、床（足元より低い床も含む）に当たった所で弾ける。
        bool hitTerrain = false;
        if (step > 0.0f && _owner.Motion.TerrainRaycast is { } terrain && terrain.Cast(previous, _orbDirection, step, out RaycastHit wall)) {

            step = wall.Distance;
            hitTerrain = true;

        }
        _orbPosition += _orbDirection * step;
        _collider.Trigger.Place(_orbPosition, new Vector3(orb.Radius * _orbScale * 2.0f));
        Character? touched = null;
        float nearest = float.PositiveInfinity;
        foreach (Character candidate in _owner.Combat.Targets) {

            if (candidate.Team != _owner.Combat.Team && candidate.IsCombatActive &&
                candidate.SyncHurtBody() is Seisei3DActionGame.Physics.Rigidbody body &&
                _collider.Trigger.Sweep(body, previous, out float fraction) && fraction < nearest) {

                touched = candidate;
                nearest = fraction;

            }

        }
        if (touched is not null) {

            _orbPosition = Vector3.Lerp(previous, _orbPosition, nearest);
            ImpactOrb(touched);
            return;

        }
        _orbTravelled += step;
        foreach (SkillVisual layer in _orbLayers) {

            layer.MoveTo(_orbPosition);

        }
        if (hitTerrain || _orbTravelled >= orb.MaximumDistance) {

            ImpactOrb(null);

        }
    }
    /// <summary>
    /// 玉が当たった時にDamageと演出を出し、玉を消す。
    /// </summary>
    /// <param name="target">今回の攻撃またはスキルの相手</param>
    private void ImpactOrb(Character? target) {

        _orbFlying = false;
        HideOrb();
        OrbSkillSettings orb = _settings;
        bool full = _orbCharge >= 1.0f;
        float effectScale = 1.0f + (_orbScale - 1.0f) * orb.ImpactScaleWeight;
        Vector3 center = target?.AimPoint ?? _orbPosition;
        float radius = (full ? Math.Max(_impactRadius, _fullImpactRadius) : _impactRadius) * effectScale;

        // 飛行用の判定を返してから着弾範囲を一度だけ生成し、全対象の現在の被弾形状と照合する。
        float damage = OrbDamageAt(_orbCharge);
        List<Character> touched = [];
        using (CombatColliderLease area = _owner.Combat.Source.CombatColliders.Rent(Seisei3DActionGame.Physics.PhysicsShape.Sphere)) {

            area.Trigger.Place(center, new Vector3(radius * 2.0f));
            area.Trigger.SetEnabled(true);
            foreach (Character candidate in _owner.Combat.Targets) {

                if (candidate.Team != _owner.Combat.Team && candidate.Overlaps(area.Trigger)) {

                    touched.Add(candidate);

                }

            }

        }
        if (touched.Count > 0) {

            ++HitSerial;

        }
        foreach (Character candidate in touched) {

            DamageApplicator.ApplySkill(owner: _owner, settings: orb, target: candidate, damage: damage,
                hitStop: orb.HitStop, stagger: full ? orb.FullStagger : orb.Stagger, powerRatio: _orbCharge);

        }
        _owner.Combat.Source.Sounds?.Play("skill_blue_hit", center);
        foreach (TimelineEvent impactEvent in orb.ImpactEvents) {

            _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = impactEvent, Target = target,
                EffectScale = effectScale, EffectOrigin = center });

        }
        if (full) {

            foreach (TimelineEvent impactEvent in orb.FullImpactEvents) {

                _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = impactEvent, Target = target,
                    EffectScale = effectScale, EffectOrigin = center });

            }

        }

    }
    /// <summary>
    /// スキル自身の名前付きDamageから、玉の溜め割合に対応するDamageを求める。
    /// </summary>
    /// <param name="ratio">最大値に対する現在値の割合</param>
    /// <returns>最大未満は補間し、最大では専用値へ跳ね上がるDamage</returns>
    private float OrbDamageAt(float ratio) {

        float minimum = _settings.DamageFor(OrbDamageKeys.Minimum);
        float charged = _settings.DamageFor(OrbDamageKeys.Charged);
        return ratio >= 1.0f ? _settings.DamageFor(OrbDamageKeys.Full) : minimum + (charged - minimum) * Math.Clamp(ratio, 0.0f, 1.0f);

    }

}
