using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの体当たり（突進・急降下）で、体の点に近い相手へ1回だけダメージを与える。
/// 回避の無敵中の相手には当たらず、回避の成立だけを知らせる（共通の判定と同じ扱い）。
/// </summary>
internal static class DragonContact {

    /// <summary>
    /// 点から半径の中に被弾形状がある相手を探し、最初の1人へダメージを与える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="point">当たりの中心（World）</param>
    /// <param name="radius">当たりの半径（m）</param>
    /// <param name="damageKey">Damage表のキー</param>
    /// <param name="knockback">相手を押す向きと強さ</param>
    /// <param name="hitStop">ヒットストップ（秒）</param>
    /// <returns>相手に触れた（当たった・回避された）ならtrue</returns>
    internal static bool TryHit(BossController owner, Vector3 point, float radius, string damageKey, Vector3 knockback, float hitStop) {

        foreach (Character target in CombatRegistry.For(owner.Scene).Characters) {

            if (target.Team == owner.Team || !target.IsCombatActive || target.DistanceToHurtShape(point) > radius) {

                continue;

            }

            if (!target.CanReceiveDamage) {

                target.NotifyAttackEvaded(owner);
                return true;

            }

            DamageInfo damage = new() {
                Source = owner,
                Damage = owner.ResolveStrikeDamage(damageKey),
                Knockback = knockback,
                HitStop = hitStop
            };
            if (target.ReceiveDamage(damage)) {

                owner.OnStrikeLanded(target);

            }

            return true;

        }

        return false;

    }

}
