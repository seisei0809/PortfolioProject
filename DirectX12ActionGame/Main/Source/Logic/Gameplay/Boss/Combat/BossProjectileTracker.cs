using System.Numerics;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛び道具の発射予約と飛んでいる弾の一覧を持ち、飛行の計算をProjectileFlight、着弾の処理をProjectileImpactへ任せる。
/// </summary>
internal sealed class BossProjectileTracker {

    // これより速い相手の動きは瞬間移動（呼び直し・演出の位置合わせ）とみなし、先読みに使わない（m/秒）。
    private const float TeleportSpeed = 30.0f;
    // 相手の速さをならす強さ（1秒あたり）。大きいほど直近の動きへ早く寄せる。
    private const float TargetVelocitySmoothing = 8.0f;

    /// <summary>
    /// 弾を撃つボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 弾の影の見え方の共通設定を保持する。最初に影を出す時に読む。
    /// </summary>
    private ProjectileShadowSettings? _shadowLook;
    /// <summary>
    /// 飛行の計算を保持する。
    /// </summary>
    private readonly BossProjectileFlight _flight;
    /// <summary>
    /// 着弾の処理を保持する。
    /// </summary>
    private readonly BossProjectileImpact _impact;
    /// <summary>
    /// 飛んでいる弾を保持する。
    /// </summary>
    private readonly List<BossProjectile> _active = [];
    /// <summary>
    /// 撃つ時刻を待っている弾を保持する。
    /// </summary>
    private readonly List<PendingShot> _pending = [];
    /// <summary>
    /// 相手の前のFrameの足元を保持する。先読みに使う移動の速さを求める。
    /// </summary>
    private Vector3? _lastTargetPosition;
    /// <summary>
    /// 相手の水平の移動の速さ（m/秒）をならして保持する。
    /// </summary>
    private Vector3 _targetVelocity;

    /// <summary>
    /// 飛んでいる弾の数を取得する。
    /// </summary>
    internal int ActiveCount => _active.Count;
    /// <summary>
    /// 撃つのを待っている弾と飛んでいる弾が1つも無いかを取得する。
    /// </summary>
    internal bool Idle => _active.Count == 0 && _pending.Count == 0;
    /// <summary>
    /// これまでに爆発した弾の数を取得する。
    /// </summary>
    internal int ImpactCount => _impact.Count;

    /// <summary>
    /// 弾を撃つボスと、地形の当たりに使うRayを受け取る。
    /// </summary>
    /// <param name="owner">弾を撃つボス</param>
    /// <param name="terrain">地形との当たりを調べるRay。無ければnull</param>
    internal BossProjectileTracker(BossController owner, Raycast? terrain) {

        _owner = owner;
        _flight = new BossProjectileFlight(owner, terrain);
        _impact = new BossProjectileImpact(owner);

    }
    /// <summary>
    /// Timelineの設定どおりに、count発をinterval秒ごとに撃つ。最初の1発はすぐ撃つ。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    internal void Fire(ProjectileTimelineEvent value) {

        for (int index = 0; index < value.Count; ++index) {

            float yaw = value.Count > 1 ? float.Lerp(-value.SweepDegrees * 0.5f, value.SweepDegrees * 0.5f, index / (float)(value.Count - 1)) : 0.0f;
            _pending.Add(new PendingShot(value, index * value.Interval, yaw));

        }

        Release(0.0f);

    }
    /// <summary>
    /// 位置と初速を決めた弾を1発撃つ。隕石のようにコードから落とす弾に使う。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="origin">撃ち出す位置</param>
    /// <param name="velocity">初速（m/秒）</param>
    /// <param name="landing">着弾点。予告を出す弾は、ここに円を出して高さに届いたら爆発する</param>
    internal void Launch(ProjectileTimelineEvent value, Vector3 origin, Vector3 velocity, Vector3? landing = null) {

        BossAreaVisual? visual = value.Telegraph && landing is Vector3 point ? _impact.CreateTelegraph(value, point) : null;
        EffekseerInstance? effect = _owner.Effects.Spawn(value.Effect, origin, BossProjectileFlight.Rotation(velocity), value.EffectScale);
        // 着弾までの秒数は、予告の溜まり具合に使う。落ちる高さと速さから近似する。
        float expected = landing is Vector3 target && velocity.LengthSquared() > 1.0e-4f ? Vector3.Distance(origin, target) / velocity.Length() : value.Lifetime;
        BossProjectile shot = new(value, origin, velocity, landing, effect, visual, Math.Max(expected, 0.01f));
        if (value.ShadowRadius > 0.0f) {

            _shadowLook ??= ProjectileShadowSettings.Load(_owner.AssetManager);
            shot.Shadow = new ProjectileShadow(_owner, value, _shadowLook);
            shot.Shadow.Update(origin, ProbeGround(origin, 0.1f));

        }

        _active.Add(shot);
        if (value.LaunchEffect.Length > 0) {

            _owner.Effects.Spawn(value.LaunchEffect, origin, BossProjectileFlight.Rotation(velocity));

        }

        if (value.LaunchSound.Length > 0) {

            _owner.Sounds?.Play(value.LaunchSound, origin);

        }

    }
    /// <summary>
    /// 待っている弾を撃ち、飛んでいる弾を動かして当たりを調べる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    internal void Tick(float deltaSeconds) {

        TrackTarget(deltaSeconds);
        Release(deltaSeconds);
        for (int index = _active.Count - 1; index >= 0; --index) {

            BossProjectile projectile = _active[index];
            if (Advance(projectile, deltaSeconds) is Vector3 impact) {

                _impact.Explode(projectile, impact);
                _active.RemoveAt(index);

            }

        }

    }
    /// <summary>
    /// 待っている弾と飛んでいる弾を、爆発させずにすべて消す。再戦や破棄で使う。
    /// </summary>
    internal void Clear() {

        foreach (BossProjectile projectile in _active) {

            _impact.Dispose(projectile);

        }

        _active.Clear();
        _pending.Clear();
        _lastTargetPosition = null;
        _targetVelocity = Vector3.Zero;

    }
    /// <summary>
    /// 指定した点の真上から下へRayを撃ち、地形（足場）の上面の高さを求める。地形のRayが無い時や足場が無い時はnull。
    /// </summary>
    /// <param name="point">調べる水平位置（高さは探し始める基準）</param>
    /// <param name="above">基準の高さから上へ離して探し始める距離（m）</param>
    /// <returns>足場の上面の高さ</returns>
    internal float? ProbeGround(Vector3 point, float above) => _flight.ProbeGround(point, above);
    /// <summary>
    /// 撃つのを待っている弾だけを取り消す。攻撃が中断された時に、まだ撃っていない分を撃たないために使う。
    /// </summary>
    internal void CancelPending() => _pending.Clear();

    /// <summary>
    /// 相手の足元の動きから、水平の移動の速さを少しずつならして求める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    private void TrackTarget(float deltaSeconds) {

        Vector3 position = _owner.Target.Position;
        if (_lastTargetPosition is Vector3 last && deltaSeconds > 1.0e-4f) {

            Vector3 velocity = GameMath.Flat(position - last) / deltaSeconds;
            // 瞬間移動（呼び直し・演出）で跳ねた値は使わない。
            if (velocity.Length() < TeleportSpeed) {

                _targetVelocity = Vector3.Lerp(_targetVelocity, velocity, Math.Clamp(deltaSeconds * TargetVelocitySmoothing, 0.0f, 1.0f));

            }

        }

        _lastTargetPosition = position;

    }
    /// <summary>
    /// 待ち時間を進め、時刻になった弾を撃つ。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    private void Release(float deltaSeconds) {

        for (int index = 0; index < _pending.Count; ++index) {

            PendingShot shot = _pending[index];
            shot.Remaining -= deltaSeconds;
            if (shot.Remaining > 0.0f) {

                continue;

            }

            _pending.RemoveAt(index--);
            Vector3 origin = Origin(shot.Event);
            Launch(shot.Event, origin, InitialVelocity(shot.Event, origin, shot.Yaw));

        }

    }
    /// <summary>
    /// 骨（無ければ足元）の位置に、ボスの正面を基準にしたずれを足して撃ち出す位置を求める。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <returns>撃ち出すWorld位置</returns>
    private Vector3 Origin(ProjectileTimelineEvent value) {

        Vector3 basePosition = _owner.Position;
        if (value.Bone.Length > 0 && EffekseerSpawner.TryGetBoneWorldPosition(_owner, value.Bone, out Vector3 bone)) {

            basePosition = bone;

        }

        Vector3 forward = _owner.Forward;
        return basePosition + GameMath.RightOf(forward) * value.Offset[0] + Vector3.UnitY * value.Offset[1] + forward * value.Offset[2];

    }
    /// <summary>
    /// 設定の狙い方に初速を求めさせる。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="origin">撃ち出す位置</param>
    /// <param name="yaw">扇の中での角度（度）</param>
    /// <returns>初速（m/秒）</returns>
    private Vector3 InitialVelocity(ProjectileTimelineEvent value, Vector3 origin, float yaw) =>
        LimitAim(value.AimMethod.InitialVelocity(new ProjectileShot(_owner, value, origin, yaw, _targetVelocity)), value, yaw);
    /// <summary>
    /// 水平の向きがボスの正面から限界の角度を超える時は、上下の成分と水平の速さを保ったまま限界の向きへ寄せる。
    /// </summary>
    /// <param name="velocity">狙い方が求めた初速</param>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="yaw">扇の中での角度（度）</param>
    /// <returns>限界の内側の初速</returns>
    private Vector3 LimitAim(Vector3 velocity, ProjectileTimelineEvent value, float yaw) {

        Vector3 flat = new(velocity.X, 0.0f, velocity.Z);
        float speed = flat.Length();
        if (value.MaxAimDegrees <= 0.0f || speed <= 1e-4f) {

            return velocity;

        }

        float limit = Math.Min(180.0f, value.MaxAimDegrees + Math.Abs(yaw));
        float facing = GameMath.YawDegreesOf(_owner.Forward);
        // 正面からの角度を-180〜180度へ直す。
        float offset = (float)Math.IEEERemainder(GameMath.YawDegreesOf(flat) - facing, 360.0);
        if (Math.Abs(offset) <= limit) {

            return velocity;

        }

        Vector3 limited = GameMath.DirectionFromYaw(facing + Math.Sign(offset) * limit) * speed;
        return new Vector3(limited.X, velocity.Y, limited.Z);

    }
    /// <summary>
    /// 弾を1Frame進める。追尾・向きが決まった時の予告・移動を順に行い、飛び続ける時は表示を新しい位置へ動かす。
    /// </summary>
    /// <param name="projectile">進める弾</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    /// <returns>爆発する位置。飛び続けるならnull</returns>
    private Vector3? Advance(BossProjectile projectile, float deltaSeconds) {

        ProjectileTimelineEvent value = projectile.Event;
        projectile.Age += deltaSeconds;
        _flight.Steer(projectile, deltaSeconds);
        // 追うのをやめて向きが決まったFrameで一度だけ、その先の着弾点へ予告を出す。
        if (value.HomingEndTelegraph && !projectile.Locked && projectile.Age >= value.HomingDelay + value.HomingSeconds) {

            projectile.Locked = true;
            if (_impact.ShowsTelegraphs && _flight.PredictTerrainHit(projectile) is (Vector3 point, float seconds)) {

                _impact.MarkLanding(projectile, point, seconds);

            }

        }

        if (_flight.Move(projectile, deltaSeconds) is Vector3 impact) {

            return impact;

        }

        _owner.Effects.Move(projectile.Effect, projectile.Position, BossProjectileFlight.Rotation(projectile.Velocity));
        projectile.Shadow?.Update(projectile.Position, _flight.ProbeGround(projectile.Position, 0.1f));
        _impact.UpdateTelegraph(projectile);
        return null;

    }

    /// <summary>
    /// 撃つ時刻を待っている1発。
    /// </summary>
    /// <param name="Event">飛び道具の設定</param>
    /// <param name="Remaining">撃つまでの残り秒数</param>
    /// <param name="Yaw">扇の中での角度（度）</param>
    private sealed record PendingShot(ProjectileTimelineEvent Event, float Remaining, float Yaw) {

        /// <summary>
        /// 撃つまでの残り秒数を取得または設定する。
        /// </summary>
        internal float Remaining { get; set; } = Remaining;

    }

}
