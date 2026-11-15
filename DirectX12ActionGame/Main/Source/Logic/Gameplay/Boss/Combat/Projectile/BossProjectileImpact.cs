using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛び道具の着弾の処理。着弾点の予告・爆発のエフェクトと音・爆発の円の判定を出し、弾の表示を片付ける。
/// </summary>
internal sealed class BossProjectileImpact {

    /// <summary>
    /// 弾を撃つボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 爆発の判定に使う設定を、弾の設定ごとに一度だけ作って保持する。
    /// </summary>
    private readonly Dictionary<ProjectileTimelineEvent, StrikeTimelineEvent> _splashes = [];

    /// <summary>
    /// これまでに爆発した弾の数を取得する。
    /// </summary>
    internal int Count { get; private set; }
    /// <summary>
    /// 範囲の予告を出す表示モードかを取得する。
    /// </summary>
    internal bool ShowsTelegraphs => _owner.Areas.Mode != BossAreaMode.Hidden;

    /// <summary>
    /// 弾を撃つボスを受け取る。
    /// </summary>
    /// <param name="owner">弾を撃つボス</param>
    internal BossProjectileImpact(BossController owner) {

        _owner = owner;

    }
    /// <summary>
    /// 着弾点に予告の円を出す。表示しないモードならnull。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="point">着弾点</param>
    /// <returns>出した予告</returns>
    internal BossAreaVisual? CreateTelegraph(ProjectileTimelineEvent value, Vector3 point) {

        if (!ShowsTelegraphs) {

            return null;

        }

        StrikeTimelineEvent splash = Splash(value);
        BossAreaVisual? visual = BossAreaRegistry.Create(_owner, splash, _owner.Areas.Style(splash));
        visual?.Update(new StrikeVolume(point, Vector3.UnitZ, 1.0f), 0.0f);
        return visual;

    }
    /// <summary>
    /// 向きが決まった弾の着弾点へ予告を出し、溜まり具合の基準にする見込みの秒数を記録する。
    /// </summary>
    /// <param name="projectile">向きが決まった弾</param>
    /// <param name="point">着弾点</param>
    /// <param name="seconds">着弾までの見込みの秒数</param>
    internal void MarkLanding(BossProjectile projectile, Vector3 point, float seconds) {

        projectile.Visual = CreateTelegraph(projectile.Event, point);
        projectile.Mark = point;
        projectile.MarkAge = projectile.Age;
        projectile.Expected = Math.Max(seconds, 0.01f);

    }
    /// <summary>
    /// 予告の溜まり具合を、予告を出してからの秒数で更新する。
    /// </summary>
    /// <param name="projectile">更新する弾</param>
    internal void UpdateTelegraph(BossProjectile projectile) {

        if (projectile.Mark is Vector3 marked) {

            float fill = (projectile.Age - projectile.MarkAge) / projectile.Expected;
            projectile.Visual?.Update(new StrikeVolume(marked, Vector3.UnitZ, 1.0f), Math.Clamp(fill, 0.0f, 1.0f));

        }

    }
    /// <summary>
    /// 弾の表示を片付け、爆発のエフェクト・音・イベントを出し、爆発の位置に円の判定を置く。
    /// </summary>
    /// <param name="projectile">爆発する弾</param>
    /// <param name="point">爆発する位置</param>
    internal void Explode(BossProjectile projectile, Vector3 point) {

        ProjectileTimelineEvent value = projectile.Event;
        Dispose(projectile);
        Count++;
        if (value.ImpactEffect.Length > 0) {

            _owner.Effects.Spawn(value.ImpactEffect, point, Vector3.Zero, value.ImpactScale);

        }

        if (value.ImpactSound.Length > 0) {

            _owner.Sounds?.Play(value.ImpactSound, point);

        }

        foreach (TimelineEvent impactEvent in value.ImpactEvents) {

            _owner.Dispatcher.Dispatch(new TimelineDispatch() { TimelineEvent = impactEvent, Target = null });

        }

        // 爆発の位置を高さの中央にした円の判定を置く。真上を跳んで越えれば当たらない。
        Vector3 forward = GameMath.FlatDirection(projectile.Velocity, 1.0e-4f, _owner.Forward);
        _owner.Strikes.BeginAt(Splash(value), point - Vector3.UnitY * (value.SplashHeight * 0.5f), forward);

    }
    /// <summary>
    /// 弾のエフェクト・予告・影を消す。
    /// </summary>
    /// <param name="projectile">消す弾</param>
    internal void Dispose(BossProjectile projectile) {

        _owner.Effects.Stop(projectile.Effect);
        projectile.Visual?.Dispose();
        projectile.Shadow?.Dispose();

    }

    /// <summary>
    /// 爆発の円の判定の設定を、弾の設定ごとに一度だけ作る。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <returns>爆発の円の判定</returns>
    private StrikeTimelineEvent Splash(ProjectileTimelineEvent value) {

        if (!_splashes.TryGetValue(value, out StrikeTimelineEvent? splash)) {

            splash = new StrikeTimelineEvent() { Type = "strike", Shape = "circle", Radius = value.SplashRadius, MaxHeight = value.SplashHeight,
                Duration = value.SplashDuration, DamageKey = value.DamageKey, Knockback = value.Knockback, HitStop = value.HitStop,
                ShowAreaByDefault = value.Telegraph || value.HomingEndTelegraph };
            _splashes.Add(value, splash);

        }

        return splash;

    }

}
