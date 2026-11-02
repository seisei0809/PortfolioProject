using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接地中のCharacterから一定周期で円形の瞬間攻撃を出す。予告表示は別Componentへ任せる。
/// </summary>
[SceneComponent("PeriodicAreaAttack")]
public sealed class PeriodicAreaAttack : Component {

    /// <summary>
    /// 攻撃開始から次の開始までの間隔を保持する。
    /// </summary>
    [SerializeField]
    private float intervalSeconds = 5.0f;
    /// <summary>
    /// 攻撃前に円形の予告を溜める時間を保持する。
    /// </summary>
    [SerializeField]
    private float windupSeconds = 2.0f;
    /// <summary>
    /// 攻撃の半径を保持する。
    /// </summary>
    [SerializeField]
    private float radius = 5.0f;
    /// <summary>
    /// ジャンプで越えられる攻撃の高さを保持する。
    /// </summary>
    [SerializeField]
    private float height = 0.6f;
    /// <summary>
    /// 命中時に与えるDamageを保持する。
    /// </summary>
    [SerializeField]
    private float damage = 5.0f;

    /// <summary>
    /// 攻撃を出す同じGameObjectのCharacterを保持する。
    /// </summary>
    private Character? actor;
    /// <summary>
    /// 攻撃と予告で共有する円の形状を保持する。
    /// </summary>
    private HitShape? shape;
    /// <summary>
    /// 次の攻撃までの残り時間を保持する。
    /// </summary>
    private float remaining;

    /// <summary>
    /// 次の攻撃までに残っている秒数を取得する。
    /// </summary>
    internal float SecondsUntilImpact => remaining;
    /// <summary>
    /// 攻撃を所定の残り秒数から開始する。
    /// </summary>
    /// <param name="seconds">命中までの秒数</param>
    internal void RestartCountdown(float seconds) {

        SettingsValidation.Number(seconds, nameof(seconds), 0, intervalSeconds, inclusiveMinimum: false);
        remaining = seconds;

    }
    /// <summary>
    /// 円形の予告を溜めた割合を取得する。
    /// </summary>
    internal float WindupProgress => Math.Clamp(1.0f - remaining / windupSeconds, 0, 1);
    /// <summary>
    /// 攻撃の足元の中心を取得する。
    /// </summary>
    internal Vector3 Origin => actor?.Position ?? Vector3.Zero;
    /// <summary>
    /// 攻撃の半径を取得する。
    /// </summary>
    internal float Radius => radius;
    /// <summary>
    /// 攻撃の高さを取得する。
    /// </summary>
    internal float Height => height;

    /// <summary>
    /// 数値を検証し、共通の円判定を準備する。
    /// </summary>
    public override void Start() {

        actor = GameObject.RequireComponent<Character>("PeriodicAreaAttackにはCharacterが必要です。");
        SettingsValidation.Number(intervalSeconds, "PeriodicAreaAttack.intervalSeconds", 0, inclusiveMinimum: false);
        SettingsValidation.Number(windupSeconds, "PeriodicAreaAttack.windupSeconds", 0, intervalSeconds, inclusiveMinimum: false);
        SettingsValidation.Number(radius, "PeriodicAreaAttack.radius", 0, inclusiveMinimum: false);
        SettingsValidation.Number(height, "PeriodicAreaAttack.height", 0, inclusiveMinimum: false);
        SettingsValidation.Number(damage, "PeriodicAreaAttack.damage", 0);
        shape = new CircleHitShape(radius);
        remaining = intervalSeconds;

    }
    /// <summary>
    /// 接地後の周期を進め、予告が満ちた瞬間だけ範囲内の相手へ通常の被弾処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">停止中は0になる経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (actor is null || shape is null || !actor.IsCombatActive || !actor.Motor.IsGrounded) {

            remaining = intervalSeconds;
            return;

        }
        float step = deltaSeconds * actor.TimeScale;
        if (step <= 0) {

            return;

        }
        remaining -= step;
        if (remaining > 0) {

            return;

        }
        // 予告とは独立して、全半径の判定をこのFrameだけ借りて返却する。
        remaining = intervalSeconds + remaining % intervalSeconds;
        using BossAttackCollider collider = new(actor.CombatColliders, shape);
        collider.Update(shape, new StrikeVolume(Origin, actor.Forward, 1), height);
        foreach (Character target in CombatRegistry.For(Scene).Characters) {

            if (target.Team == actor.Team || !target.IsCombatActive || target.Position.Y - Origin.Y > height || !collider.Touches(target)) {

                continue;

            }
            if (!target.CanReceiveDamage) {

                target.NotifyAttackEvaded(actor);
                continue;

            }
            DamageApplicator.Apply(actor, target, damage, Vector3.Zero, 0.0f);

        }

    }
    /// <summary>
    /// 非表示中の周期を持ち越さない。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            remaining = intervalSeconds;

        }

    }

}
