using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛び道具の飛行の計算。重力・追尾で速度を変えて位置を進め、地形・着弾点・相手に当たった位置を返す。表示や判定の生成は行わない。
/// </summary>
internal sealed class BossProjectileFlight {

    // 弾の真下の足場を探す、調べ始めの高さから下への距離（m）。雲海の上の回廊を全て通り抜けて届く長さ。
    private const float GroundProbeDepth = 80.0f;
    // 向きが決まった弾の着弾点を探す時に、軌道を区切る秒数。
    private const float PredictStepSeconds = 0.05f;

    /// <summary>
    /// 弾を撃つボスを保持する。相手とチームの判定に使う。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 地形との当たりを調べるRayを保持する。無ければ地形には当たらない。
    /// </summary>
    private readonly Raycast? _terrain;

    /// <summary>
    /// 弾を撃つボスと、地形の当たりに使うRayを受け取る。
    /// </summary>
    /// <param name="owner">弾を撃つボス</param>
    /// <param name="terrain">地形との当たりを調べるRay。無ければnull</param>
    internal BossProjectileFlight(BossController owner, Raycast? terrain) {

        _owner = owner;
        _terrain = terrain;

    }
    /// <summary>
    /// 指定した点の真上から下へRayを撃ち、地形（足場）の上面の高さを求める。地形のRayが無い時や足場が無い時はnull。
    /// </summary>
    /// <param name="point">調べる水平位置（高さは探し始める基準）</param>
    /// <param name="above">基準の高さから上へ離して探し始める距離（m）</param>
    /// <returns>足場の上面の高さ</returns>
    internal float? ProbeGround(Vector3 point, float above) {

        if (_terrain is null) {

            return null;

        }

        Vector3 from = point + Vector3.UnitY * above;
        return _terrain.Cast(from, -Vector3.UnitY, above + GroundProbeDepth, out RaycastHit hit) ? hit.Position.Y : null;

    }
    /// <summary>
    /// 追尾の時間の中なら、決めた角度の範囲で進む向きを相手の狙いの位置へ曲げる。
    /// </summary>
    /// <param name="projectile">曲げる弾</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    internal void Steer(BossProjectile projectile, float deltaSeconds) {

        ProjectileTimelineEvent value = projectile.Event;
        if (value.HomingSeconds <= 0.0f || projectile.Age < value.HomingDelay || projectile.Age >= value.HomingDelay + value.HomingSeconds
            || !_owner.Target.IsAlive) {

            return;

        }

        float speed = value.HomingSpeed > 0.0f ? value.HomingSpeed : projectile.Velocity.Length();
        Vector3 desired = _owner.Target.AimPoint - projectile.Position;
        if (desired.LengthSquared() < 1.0e-4f || projectile.Velocity.LengthSquared() < 1.0e-6f) {

            return;

        }

        Vector3 current = Vector3.Normalize(projectile.Velocity);
        desired = Vector3.Normalize(desired);
        float angle = MathF.Acos(Math.Clamp(Vector3.Dot(current, desired), -1.0f, 1.0f));
        float maximum = GameMath.DegreesToRadians(value.HomingTurnDegrees) * deltaSeconds;
        Vector3 direction = angle <= maximum || angle < 1.0e-4f ? desired : Vector3.Normalize(Slerp(current, desired, maximum / angle));
        projectile.Velocity = direction * speed;

    }
    /// <summary>
    /// 重力で速度を変えて位置を1Frame進める。地形・着弾点・相手に当たるか寿命が尽きたら、爆発する位置を返す。
    /// </summary>
    /// <param name="projectile">進める弾</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    /// <returns>爆発する位置。飛び続けるならnull</returns>
    internal Vector3? Move(BossProjectile projectile, float deltaSeconds) {

        ProjectileTimelineEvent value = projectile.Event;
        projectile.Velocity -= Vector3.UnitY * (value.Gravity * deltaSeconds);
        Vector3 from = projectile.Position;
        Vector3 to = from + projectile.Velocity * deltaSeconds;
        Vector3 step = to - from;
        float length = step.Length();
        // 地形（回廊・柱）に当たったら、当たった面の位置で爆発する。
        if (value.Terrain && _terrain is not null && length > 1.0e-4f && _terrain.Cast(from, step, length, out RaycastHit hit)) {

            return hit.Position;

        }

        if (projectile.Landing is Vector3 landing && to.Y <= landing.Y) {

            return new Vector3(to.X, landing.Y, to.Z);

        }

        foreach (Character target in CombatRegistry.For(_owner.Scene).Characters) {

            if (target.Team != _owner.Team && target.IsCombatActive && Touches(target, to, value)) {

                return to;

            }

        }

        projectile.Position = to;
        return projectile.Age >= value.Lifetime ? to : null;

    }
    /// <summary>
    /// 弾の位置が相手の被弾形状に触れているかを調べる。縦の長さを持つ弾は、中心を挟む縦の線の上を半径の間隔で調べる。
    /// </summary>
    /// <param name="target">相手</param>
    /// <param name="center">弾の中心</param>
    /// <param name="value">弾の設定</param>
    /// <returns>触れていればtrue</returns>
    private static bool Touches(Character target, Vector3 center, ProjectileTimelineEvent value) {

        if (value.HitHeight <= 0.0f) {

            return target.DistanceToHurtShape(center) <= value.Radius;

        }

        int steps = Math.Max(1, (int)MathF.Ceiling(value.HitHeight / Math.Max(value.Radius, 0.1f)));
        for (int i = 0; i <= steps; i++) {

            Vector3 point = center + Vector3.UnitY * (value.HitHeight * (i / (float)steps - 0.5f));
            if (target.DistanceToHurtShape(point) <= value.Radius) {

                return true;

            }

        }
        return false;

    }
    /// <summary>
    /// 今の速度と重力のまま飛んだ時に、残りの寿命の間に地形へ当たる点と、そこまでの見込みの秒数を求める。
    /// </summary>
    /// <param name="projectile">向きが決まった弾</param>
    /// <returns>当たる点と秒数。当たらなければnull</returns>
    internal (Vector3 Point, float Seconds)? PredictTerrainHit(BossProjectile projectile) {

        if (_terrain is null) {

            return null;

        }

        // 重力があれば曲がるので、短い区間に分けてRayを撃つ。
        ProjectileTimelineEvent value = projectile.Event;
        Vector3 position = projectile.Position;
        Vector3 velocity = projectile.Velocity;
        for (float time = 0.0f; time < value.Lifetime - projectile.Age; time += PredictStepSeconds) {

            velocity -= Vector3.UnitY * (value.Gravity * PredictStepSeconds);
            Vector3 move = velocity * PredictStepSeconds;
            float length = move.Length();
            if (length > 1.0e-4f && _terrain.Cast(position, move, length, out RaycastHit hit)) {

                return (hit.Position, time + Vector3.Distance(position, hit.Position) / Math.Max(velocity.Length(), 1.0e-3f));

            }

            position += move;

        }

        return null;

    }
    /// <summary>
    /// 進む向きから、エフェクトの向き（Euler角、度）を求める。
    /// </summary>
    /// <param name="velocity">進む速度</param>
    /// <returns>X（下向きが正）とYの回転</returns>
    internal static Vector3 Rotation(Vector3 velocity) {

        float horizontal = MathF.Sqrt(velocity.X * velocity.X + velocity.Z * velocity.Z);
        if (horizontal < 1.0e-4f && MathF.Abs(velocity.Y) < 1.0e-4f) {

            return Vector3.Zero;

        }

        float yaw = GameMath.RadiansToDegrees(MathF.Atan2(velocity.X, velocity.Z));
        float pitch = GameMath.RadiansToDegrees(MathF.Atan2(-velocity.Y, horizontal));
        return new Vector3(pitch, yaw, 0.0f);

    }

    /// <summary>
    /// 二つの単位ベクトルの間を球面で補間する。
    /// </summary>
    /// <param name="from">始めの向き</param>
    /// <param name="to">終わりの向き</param>
    /// <param name="t">進み（0から1）</param>
    /// <returns>補間した向き</returns>
    private static Vector3 Slerp(Vector3 from, Vector3 to, float t) {

        float dot = Math.Clamp(Vector3.Dot(from, to), -1.0f, 1.0f);
        float theta = MathF.Acos(dot) * t;
        Vector3 relative = to - from * dot;
        relative = relative.LengthSquared() > 1.0e-8f ? Vector3.Normalize(relative) : GameMath.RightOf(from);
        return from * MathF.Cos(theta) + relative * MathF.Sin(theta);

    }

}
