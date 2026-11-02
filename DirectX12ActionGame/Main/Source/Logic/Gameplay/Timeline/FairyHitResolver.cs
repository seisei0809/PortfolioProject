using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精が相手へ届いた時のDamage適用・命中演出・Camera揺れ・締めの演出を担当する。
/// </summary>
internal sealed class FairyHitResolver {

    /// <summary>
    /// 攻撃元のCharacterを取得または設定する。
    /// </summary>
    public required Character Owner { get; init; }
    /// <summary>
    /// 妖精の命中で発生するCameraの揺れを受ける送り先を取得または設定する。
    /// </summary>
    public required ICameraImpulseSink? CameraSink { get; init; }
    /// <summary>
    /// 命中Effectを発生させる送り先を取得または設定する。
    /// </summary>
    public required EffectSpawner? Effects { get; init; }
    /// <summary>
    /// スキルから得る対象別のDamage倍率を取得または設定する。nullなら常に1。
    /// </summary>
    public required Func<Character, float>? DamageMultiplier { get; init; }
    /// <summary>
    /// 締めイベントをTimelineへ配信する関数を取得または設定する。
    /// </summary>
    public required Action<TimelineEvent, Character?, float, Vector3> DispatchFinal { get; init; }

    /// <summary>
    /// 最初の有効接触へDamageを適用し、命中演出と最後の妖精の通知を送る。
    /// </summary>
    /// <param name = "hit">呼び出し時に固定した実行情報</param>
    internal void Resolve(FairyHit hit) {

        FairyTimelineEvent timelineEvent = hit.TimelineEvent;
        Character? target = hit.Target;
        Vector3 position = hit.Position;
        bool isLast = hit.IsLast;
        Func<Character, Vector3, bool>? onFairyHit = hit.OnFairyHit;
        float baseDamage = hit.BaseDamage;
        float effectScale = hit.EffectScale;
        ImpactScale impact = hit.Impact;
        Vector3 attackDirection = hit.AttackDirection;
        if (target is null || baseDamage <= 0.0f || !target.CanReceiveDamage) {

            return;

        }

        // 属性やスキルの倍率を掛けて、この妖精1体のDamageを確定する。
        float skillScale = hit.Session is AttackSession session ? session.DamageMultiplier(target) : DamageMultiplier?.Invoke(target) ?? 1.0f;
        float damage = baseDamage * impact.Damage * skillScale;
        if (!DamageApplicator.Apply(source: Owner, target: target, damage: damage, knockback: Vector3.Zero,
            hitStop: timelineEvent.HitStop * impact.HitStop, stagger: timelineEvent.Stagger * impact.Stagger, breakScale: impact.Break)) {

            return;

        }

        // Damageと加点を処理してから演出だけをまとめる。後続の妖精のDamageは捨てない。
        if (onFairyHit?.Invoke(target, attackDirection) == false) {

            return;

        }

        PlayHitEffect(timelineEvent: timelineEvent, position: position, effectScale: effectScale, attackDirection: attackDirection);
        if (timelineEvent.Shake > 0.0f) {

            CameraSink?.Play(timelineEvent);

        }

        // 締めの演出は、相手へ届いた時だけ最後の妖精の到達に合わせて出す。
        if (isLast && target is not null) {

            foreach (TimelineEvent finalEvent in timelineEvent.FinalEvents) {

                DispatchFinal(finalEvent, target, effectScale, attackDirection);

            }

        }

    }

    /// <summary>
    /// 妖精の命中位置へ攻撃方向に合わせたParticleを配置する。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    /// <param name = "position">World空間の発生位置</param>
    /// <param name = "effectScale">今回のParticleの拡大倍率</param>
    /// <param name = "attackDirection">発射時に固定したWorld空間の攻撃方向</param>
    private void PlayHitEffect(FairyTimelineEvent timelineEvent, Vector3 position, float effectScale, Vector3 attackDirection) {

        if (!string.IsNullOrWhiteSpace(timelineEvent.Effect)) {

            Effects?.Spawn(effect: timelineEvent.Effect, position: position, scale: effectScale, timeScale: 1.0f,
                owner: Owner, rotation: TimelineEffectPlacement.Rotation(timelineEvent, attackDirection));

        }

    }

}
