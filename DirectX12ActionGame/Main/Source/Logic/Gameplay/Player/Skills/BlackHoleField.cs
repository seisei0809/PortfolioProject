using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルから委譲される独立したBlackHoleFieldの状態と見た目。
/// </summary>
internal sealed class BlackHoleField {

    /// <summary>
    /// この部品の型付き設定を保持する。
    /// </summary>
    private readonly BlackHoleSkillSettings _settings;
    /// <summary>
    /// スキルを使うPlayerを保持する。
    /// </summary>
    private readonly PlayerSkillContext _owner;
    /// <summary>
    /// 紫影のブラックホールの見た目（円盤・縁・吸い込まれる粒）の層を保持する。同じ位置に重ねる。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _blackHoleLayers;
    /// <summary>
    /// ブラックホールの目印・出現・崩壊のEffectを出すEffectSpawnerを保持する。Sceneになければnull。
    /// </summary>
    private readonly EffectSpawner? _effects;
    /// <summary>
    /// 詠唱の開始時に決めた、ブラックホールを置く地点を保持する。
    /// </summary>
    private Vector3 _plannedBlackHole;
    /// <summary>
    /// 詠唱の開始時にLock-onしていた敵を保持する。していなければnull。
    /// </summary>
    private Character? _plannedBlackHoleTarget;
    /// <summary>
    /// 展開中のブラックホールの中心を保持する。
    /// </summary>
    private Vector3 _blackHoleCenter;
    /// <summary>
    /// ブラックホールが現れてからの経過秒数を保持する。
    /// </summary>
    private float _blackHoleElapsed;
    /// <summary>
    /// 次の継続Damageまでの残り秒数を保持する。
    /// </summary>
    private float _blackHoleTickRemaining;
    /// <summary>
    /// この領域がデバフを付与した敵を保持する。終了時は付与元単位で解除する。
    /// </summary>
    private readonly HashSet<Character> _affected = [];
    /// <summary>
    /// 展開中の球Triggerを保持する。
    /// </summary>
    private CombatColliderLease? _collider;
    /// <summary>
    /// 壁の手前に置いた時、足元の地面を探すため中心の高さより下へ余分に撃つ距離（m）。
    /// </summary>
    private const float GroundSearchDistance = 10.0f;

    /// <summary>
    /// 紫影のブラックホールの再使用待ちの残り秒数を取得する。
    /// </summary>
    internal float BlackHoleCooldownRemaining { get; private set; }
    /// <summary>
    /// ブラックホールが展開中かを取得する。
    /// </summary>
    internal bool BlackHoleActive { get; private set; }
    /// <summary>
    /// 展開中のブラックホールが崩れるまでの残り秒数を取得する。展開中でなければ0。
    /// </summary>
    internal float BlackHoleRemaining => BlackHoleActive ? MathF.Max(0.0f, _settings.Duration - _blackHoleElapsed) : 0.0f;
    /// <summary>
    /// 展開中のブラックホールの中心を取得する。展開中でなければ意味を持たない。
    /// </summary>
    internal Vector3 BlackHoleCenter => _blackHoleCenter;
    /// <summary>
    /// ブラックホールを詠唱できるかを取得する。再使用待ちが終わっていて、展開中でないこと。
    /// </summary>
    internal bool BlackHoleReady => BlackHoleCooldownRemaining <= 0.0f && !BlackHoleActive;
    /// <summary>
    /// 所有者・設定・解決済みの見た目へ接続する。
    /// </summary>
    /// <param name="owner">スキルが使う実行文脈</param>
    /// <param name="settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name="visuals">配置または解除するVisualの一覧</param>
    internal BlackHoleField(PlayerSkillContext owner, BlackHoleSkillSettings settings, IReadOnlyList<SkillVisual> visuals) {

        _owner = owner;
        _settings = settings;
        _blackHoleLayers = visuals;
        _effects = owner.Presentation.Effects;

    }
    /// <summary>
    /// 再使用待ちの進捗を割合で設定する。
    /// </summary>
    /// <param name="ratio">0から1の使用準備の進捗</param>
    internal void SetCooldownProgress(float ratio) {

        SettingsValidation.Number(ratio, nameof(ratio), 0, 1);
        BlackHoleCooldownRemaining = _settings.Cooldown * (1 - ratio);

    }
    /// <summary>
    /// ブラックホールの詠唱を始める。置く地点を決めて地面へ目印を出し、Playerが向く水平方向を返す。 Lock-on中なら、その敵へ撃ったRayの当たった手前か敵の位置を地点にする。していなければ、正面へ distanceWithoutLockOn だけ離した場所を地点にする。
    /// </summary>
    /// <returns>狙う向き（水平の単位ベクトル）</returns>
    internal Vector3 BeginBlackHoleCast() {

        BlackHoleSkillSettings hole = _settings;
        // Lock-on中の生きた敵がいればその方向、いなければ正面を水平に倒して狙う向きにする。
        Character? locked = _owner.Combat.Target?.Character is { IsAlive: true } lockedCharacter ? lockedCharacter : null;
        Vector3 aim = _owner.Motion.Forward;
        if (locked is not null) {

            Vector3 toLocked = GameMath.Flat(locked.Position - _owner.Motion.Position);
            if (toLocked.LengthSquared() > PlayerThresholds.DegenerateDirectionSquared) {

                aim = Vector3.Normalize(toLocked);

            }

        }

        // 置く地点を決める。目印は地面の同じ地点に出す。
        _plannedBlackHoleTarget = locked;
        (Vector3 ground, Vector3 center) = PlanBlackHole(locked);
        _plannedBlackHole = center;
        if (!string.IsNullOrWhiteSpace(hole.MarkerEffect)) {

            _effects?.Spawn(effect: hole.MarkerEffect, position: ground, scale: 1.0f, timeScale: 1.0f, owner: _owner.Combat.Source);

        }

        return aim;

    }
    /// <summary>
    /// 詠唱で決めた地点にブラックホールを置き、出現のEffectと円盤・縁・吸い込まれる粒を出す。再使用待ちもここから始まる。 Lock-on対象が残っていればその時点の位置へ置き、詠唱中に倒れたり消えたりしていた場合は、Lock-onしていない時と同じ正面の地点へ置く。
    /// </summary>
    internal void GenerateBlackHole() {

        BlackHoleSkillSettings hole = _settings;
        // Lock-on対象が残っていれば現在位置へ、倒れたり消えたりしていれば正面の地点へ置く。
        _blackHoleCenter = _plannedBlackHole;
        if (_plannedBlackHoleTarget is not null) {

            Character? target = _plannedBlackHoleTarget.IsAlive && _plannedBlackHoleTarget.IsRuntimeReady ? _plannedBlackHoleTarget : null;
            _blackHoleCenter = PlanBlackHole(target).Center;

        }

        _plannedBlackHoleTarget = null;
        _blackHoleElapsed = 0.0f;
        _blackHoleTickRemaining = hole.TickSeconds;
        BlackHoleActive = true;
        _owner.Combat.Source.Sounds?.SetLoop("skill_purple_loop", _owner.Combat.Source, true, _blackHoleCenter);
        _collider?.Dispose();
        _collider = _owner.Combat.Source.CombatColliders.Rent(Seisei3DActionGame.Physics.PhysicsShape.Sphere);
        _collider.Trigger.Place(_blackHoleCenter, new Vector3(hole.Radius * 2.0f));
        _collider.Trigger.SetEnabled(true);
        BlackHoleCooldownRemaining = hole.Cooldown;
        if (!string.IsNullOrWhiteSpace(hole.SpawnEffect)) {

            _effects?.Spawn(effect: hole.SpawnEffect, position: _blackHoleCenter, scale: hole.VisualScale,
                timeScale: 1.0f, owner: _owner.Combat.Source);

        }

        foreach (SkillVisual layer in _blackHoleLayers) {

            layer.SetScale(hole.VisualScale);
            layer.Show(_blackHoleCenter);

        }

        foreach (TimelineEvent generateEvent in hole.GenerateEvents) {

            _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = generateEvent, Target = null });

        }

    }
    /// <summary>
    /// 展開中のブラックホールの範囲内にいる敵へ、紫影の射撃に掛けるDamage倍率を返す。範囲外や展開していない時は1。
    /// </summary>
    /// <param name="target">今回の攻撃またはスキルの相手</param>
    /// <returns>Damage倍率</returns>
    internal float BlackHoleDamageMultiplier(Character target) => BlackHoleActive && _collider is { IsActive: true } && target.Overlaps(_collider.Trigger) ? _settings.VoidDamageMultiplier : 1.0f;
    /// <summary>
    /// 経過時間を部品の状態へ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(float deltaSeconds) {

        BlackHoleCooldownRemaining = MathF.Max(0.0f, BlackHoleCooldownRemaining - deltaSeconds);
        if (BlackHoleActive) {

            UpdateBlackHole(deltaSeconds);

        }

    }
    /// <summary>
    /// 状態と見た目を初期化する。
    /// </summary>
    internal void Reset() {

        BlackHoleCooldownRemaining = 0.0f;
        Cancel();

    }
    /// <summary>
    /// 再使用待ちを戻さず、展開中と詠唱予定の領域だけを消す。
    /// </summary>
    internal void Cancel() {

        ReleaseDebuffs();
        BlackHoleActive = false;
        _owner.Combat.Source.Sounds?.SetLoop("skill_purple_loop", _owner.Combat.Source, false);
        _plannedBlackHoleTarget = null;
        foreach (SkillVisual visual in _blackHoleLayers) {

            visual.Hide();

        }

    }

    /// <summary>
    /// 被弾形状の論理中心からブラックホールまでの上下を含む差を求める。
    /// </summary>
    /// <param name="target">吸引する対象</param>
    /// <returns>ブラックホールへの3次元の差</returns>
    private Vector3 PullOffset(Character target) => _blackHoleCenter - (target.Position + Vector3.UnitY * target.Settings.HurtboxHeight);
    /// <summary>
    /// ブラックホールを置く地点（足元と中心）を決める。距離の上限は持たない。
    /// Lock-on中なら、Playerの体の高さからその敵の狙い位置へ地形のRayを撃ち、間に壁などがあれば当たった面から wallMargin だけ手前、なければ敵の足元の上に置く。
    /// いなければPlayerの正面へ distanceWithoutLockOn だけ離した足元の上に置く。
    /// </summary>
    /// <param name="locked">現在Lock-onしている対象。いなければnull</param>
    /// <returns>目印を出す足元の地点と、ブラックホールの中心</returns>
    private (Vector3 Ground, Vector3 Center) PlanBlackHole(Character? locked) {

        BlackHoleSkillSettings hole = _settings;
        if (locked is null) {

            Vector3 front = _owner.Motion.Position + _owner.Motion.Forward * hole.DistanceWithoutLockOn;
            return (front, front + Vector3.UnitY * hole.Height);

        }

        // Playerから敵へ撃ったRayが途中の地形に当たれば、その手前に置く。足元は真下の地面を探す。
        Vector3 from = _owner.Motion.AimPoint;
        Vector3 toTarget = locked.AimPoint - from;
        float distance = toTarget.Length();
        Raycast? raycast = _owner.Motion.TerrainRaycast;
        if (raycast is not null && distance > PlayerThresholds.DegenerateDirectionSquared
            && raycast.Cast(from, toTarget / distance, distance, out RaycastHit hit)) {

            Vector3 direction = toTarget / distance;
            Vector3 center = hit.Position - direction * MathF.Min(hole.WallMargin, hit.Distance);
            Vector3 ground = raycast.Cast(center, -Vector3.UnitY, hole.Height + GroundSearchDistance, out RaycastHit floor)
                ? floor.Position : center - Vector3.UnitY * hole.Height;
            return (ground, center);

        }

        return (locked.Position, locked.Position + Vector3.UnitY * hole.Height);

    }
    /// <summary>
    /// 展開中のブラックホールを進める。範囲内の敵を中心へ引き寄せ、一定間隔で継続Damageを与え、時間が来たら崩す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    private void UpdateBlackHole(float deltaSeconds) {

        BlackHoleSkillSettings hole = _settings;
        _blackHoleElapsed += deltaSeconds;
        if (_blackHoleElapsed >= hole.Duration) {

            CollapseBlackHole();
            return;

        }

        // 継続Damageの時刻を数える。1Frameに複数回分が溜まっても取りこぼさない。
        int ticks = 0;
        _blackHoleTickRemaining -= deltaSeconds;
        while (_blackHoleTickRemaining <= 0.0f) {

            _blackHoleTickRemaining += hole.TickSeconds;
            ++ticks;

        }

        foreach (Character enemy in _owner.Combat.Targets) {

            if (enemy.Team == _owner.Combat.Team || !enemy.IsCombatActive) {

                continue;

            }

            Vector3 toCenter = PullOffset(enemy);
            float distance = toCenter.Length();
            if (_collider is not { IsActive: true } || !enemy.Overlaps(_collider.Trigger)) {

                continue;

            }

            // 範囲内にいる間は、中心で止まっていても移動を制限中として扱う。
            PullRestraintDebuff restraint = enemy.Debuffs.Find<PullRestraintDebuff>(this,
                hole.Debuff.Id) ?? enemy.Debuffs.Add(new PullRestraintDebuff(this, hole.Debuff, enemy.Motor));
            restraint.Refresh(hole.RestrainSeconds);
            _affected.Add(enemy);
            // 被弾形状の中心を吸引点へ近づける。縦横の合計移動量を制限し、重力と地面への瞬間移動を競合させない。
            restraint.MoveTowards(enemy.Motor.Position + toCenter, hole.PullSpeedAt(distance) * deltaSeconds, hole.HoldDistance);

            // 継続Damageは敵の行動を止めない。
            for (int tick = 0; tick < ticks && enemy.CanReceiveDamage; ++tick) {

                DamageApplicator.ApplySkill(owner: _owner, settings: _settings, target: enemy,
                    damage: _settings.DamageFor(BlackHoleDamageKeys.Tick), hitStop: 0.0f, flinch: false);

            }

        }

    }
    /// <summary>
    /// ブラックホールを崩す。見た目を止め、崩壊のEffectとイベントを出す。
    /// </summary>
    private void CollapseBlackHole() {

        ReleaseDebuffs();
        BlackHoleSkillSettings hole = _settings;
        BlackHoleActive = false;
        _owner.Combat.Source.Sounds?.SetLoop("skill_purple_loop", _owner.Combat.Source, false);
        foreach (SkillVisual layer in _blackHoleLayers) {

            layer.Hide();

        }

        if (!string.IsNullOrWhiteSpace(hole.CollapseEffect)) {

            _effects?.Spawn(effect: hole.CollapseEffect, position: _blackHoleCenter, scale: hole.VisualScale,
                timeScale: 1.0f, owner: _owner.Combat.Source);

        }

        foreach (TimelineEvent collapseEvent in hole.CollapseEvents) {

            _owner.Presentation.Dispatch(new TimelineDispatch() { TimelineEvent = collapseEvent, Target = null });

        }

    }
    /// <summary>
    /// 終了時に自身が付与した移動制限だけを解除する。
    /// </summary>
    private void ReleaseDebuffs() {

        _collider?.Dispose();
        _collider = null;
        foreach (Character enemy in _affected) {

            enemy.Debuffs.RemoveSource(this);

        }
        _affected.Clear();

    }

}
