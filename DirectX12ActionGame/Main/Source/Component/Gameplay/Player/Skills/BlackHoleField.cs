using System.Numerics;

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
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name = "visuals">配置または解除するVisualの一覧</param>
    internal BlackHoleField(PlayerSkillContext owner, BlackHoleSkillSettings settings, IReadOnlyList<SkillVisual> visuals) {

        _owner = owner;
        _settings = settings;
        _blackHoleLayers = visuals;
        _effects = owner.Effects;

    }
    /// <summary>
    /// ブラックホールの詠唱を始める。置く地点を決めて地面へ目印を出し、Playerが向く水平方向を返す。 Lock-on中なら、その敵の水平位置を地点にする。していなければ、正面へ distanceWithoutLockOn だけ離した場所を地点にする。
    /// </summary>
    /// <returns>狙う向き（水平の単位ベクトル）</returns>
    internal Vector3 BeginBlackHoleCast() {

        BlackHoleSkillSettings hole = _settings;
        // Lock-on中の生きた敵がいればその方向、いなければ正面を水平に倒して狙う向きにする。
        Character? locked = _owner.LockOnTarget?.Character is { IsAlive: true } lockedCharacter ? lockedCharacter : null;
        Vector3 aim = _owner.Forward;
        if (locked is not null) {

            Vector3 toLocked = locked.Position - _owner.Position;
            toLocked.Y = 0.0f;
            if (toLocked.LengthSquared() > 0.0001f) {

                aim = Vector3.Normalize(toLocked);

            }

        }

        // 置く地点を決める。目印は地面の同じ地点に出す。
        _plannedBlackHoleTarget = locked;
        Vector3 ground = PlanBlackHoleGround(locked);
        _plannedBlackHole = ground + Vector3.UnitY * hole.Height;
        if (!string.IsNullOrWhiteSpace(hole.MarkerEffect)) {

            _effects?.Spawn(effect: hole.MarkerEffect, position: ground, scale: 1.0f, timeScale: 1.0f, owner: _owner.DamageSource);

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
            _blackHoleCenter = PlanBlackHoleGround(target) + Vector3.UnitY * hole.Height;

        }

        _plannedBlackHoleTarget = null;
        _blackHoleElapsed = 0.0f;
        _blackHoleTickRemaining = hole.TickSeconds;
        BlackHoleActive = true;
        BlackHoleCooldownRemaining = hole.Cooldown;
        if (!string.IsNullOrWhiteSpace(hole.SpawnEffect)) {

            _effects?.Spawn(effect: hole.SpawnEffect, position: _blackHoleCenter, scale: 1.0f, timeScale: 1.0f, owner: _owner.DamageSource);

        }

        foreach (SkillVisual layer in _blackHoleLayers) {

            layer.Show(_blackHoleCenter);

        }

        foreach (TimelineEvent generateEvent in hole.GenerateEvents) {

            _owner.Dispatch(new TimelineDispatch() { TimelineEvent = generateEvent, Target = null });

        }

    }
    /// <summary>
    /// 展開中のブラックホールの範囲内にいる敵へ、紫影の射撃に掛けるDamage倍率を返す。範囲外や展開していない時は1。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>Damage倍率</returns>
    internal float BlackHoleDamageMultiplier(Character target) => BlackHoleActive && HorizontalDistance(target.Position, _blackHoleCenter) <= _settings.Radius ? _settings.VoidDamageMultiplier : 1.0f;
    /// <summary>
    /// 経過時間を部品の状態へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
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
        BlackHoleActive = false;
        _plannedBlackHoleTarget = null;
        foreach (SkillVisual visual in _blackHoleLayers) {

            visual.Hide();

        }

    }

    /// <summary>
    /// 2点の水平距離を求める。
    /// </summary>
    /// <param name = "left">払いまたは曲線の左側の制御位置</param>
    /// <param name = "right">Camera基準または払い基準の右方向</param>
    /// <returns>水平距離（m）</returns>
    private static float HorizontalDistance(Vector3 left, Vector3 right) => MathF.Sqrt((left.X - right.X) * (left.X - right.X) + (left.Z - right.Z) * (left.Z - right.Z));
    /// <summary>
    /// ブラックホールの足元の地点を決める。Lock-on中ならその敵の足元、いなければPlayerの正面を、Arenaの縁から margin だけ内側へ収める。
    /// </summary>
    /// <param name = "locked">現在Lock-onしている対象の取得口</param>
    /// <returns>地面の高さの地点</returns>
    private Vector3 PlanBlackHoleGround(Character? locked) {

        BlackHoleSkillSettings hole = _settings;
        Vector3 ground = locked is not null ? locked.Position : _owner.Position + _owner.Forward * hole.DistanceWithoutLockOn;
        if (_owner.Motor.ArenaRadius > 0.0f) {

            float limit = _owner.Motor.ArenaRadius - hole.ArenaMargin;
            Vector2 planar = new(ground.X, ground.Z);
            if (planar.Length() > limit) {

                planar = limit > 0.0f ? Vector2.Normalize(planar) * limit : Vector2.Zero;
                ground = new Vector3(planar.X, ground.Y, planar.Y);

            }

        }

        return ground;

    }
    /// <summary>
    /// 展開中のブラックホールを進める。範囲内の敵を中心へ引き寄せ、一定間隔で継続Damageを与え、時間が来たら崩す。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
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

        foreach (Character enemy in _owner.Combatants) {

            if (enemy.Team == _owner.Team || !enemy.IsAlive || !enemy.IsRuntimeReady) {

                continue;

            }

            Vector3 toCenter = _blackHoleCenter - enemy.Position;
            toCenter.Y = 0.0f;
            float distance = toCenter.Length();
            if (distance > hole.Radius) {

                continue;

            }

            // 中心へ近いほど速く引き寄せ、中心の手前 HoldDistance で止める。1Frameの移動は残りの距離を超えない。
            if (distance > hole.HoldDistance && distance > float.Epsilon) {

                float step = MathF.Min(hole.PullSpeedAt(distance) * deltaSeconds, distance - hole.HoldDistance);
                enemy.Motor.MoveHorizontal(toCenter / distance * step);

            }

            // 継続Damageは敵の行動を止めない。
            for (int tick = 0; tick < ticks && enemy.CanReceiveDamage; ++tick) {

                DamageApplicator.Apply(source: _owner.DamageSource, target: enemy, damage: _owner.Damage.Skill(_settings.Id, BlackHoleDamageKeys.Tick), knockback: Vector3.Zero, hitStop: 0.0f, stagger: 0.0f, flinch: false);

            }

        }

    }
    /// <summary>
    /// ブラックホールを崩す。見た目を止め、崩壊のEffectとイベントを出す。
    /// </summary>
    private void CollapseBlackHole() {

        BlackHoleSkillSettings hole = _settings;
        BlackHoleActive = false;
        foreach (SkillVisual layer in _blackHoleLayers) {

            layer.Hide();

        }

        if (!string.IsNullOrWhiteSpace(hole.CollapseEffect)) {

            _effects?.Spawn(effect: hole.CollapseEffect, position: _blackHoleCenter, scale: 1.0f, timeScale: 1.0f, owner: _owner.DamageSource);

        }

        foreach (TimelineEvent collapseEvent in hole.CollapseEvents) {

            _owner.Dispatch(new TimelineDispatch() { TimelineEvent = collapseEvent, Target = null });

        }

    }

}
