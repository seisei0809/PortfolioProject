using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛行やスキルから共通のDamage受付へ接続する。
/// </summary>
internal static class DamageApplicator {

    /// <summary>
    /// 命中情報を対象へ渡し、Damageを受け付けたかを返す。
    /// </summary>
    /// <param name = "source">命中情報または描画Poseの取得元</param>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "damage">与えるDamage量</param>
    /// <param name = "knockback">Knockback</param>
    /// <param name = "hitStop">HitStop</param>
    /// <param name = "stagger">Stagger</param>
    /// <param name = "flinch">Flinch</param>
    /// <param name = "breakScale">相手のBreakゲージの溜まりへ掛ける倍率</param>
    /// <returns>Applyの処理結果</returns>
    internal static bool Apply(Character source, Character target, float damage, Vector3 knockback, float hitStop,
        float stagger = 0, bool flinch = true, float breakScale = 1.0f) {

        return target.ReceiveDamage(new DamageInfo { Source = source, Damage = damage, Knockback = knockback,
            HitStop = hitStop, Stagger = stagger, Flinch = flinch, BreakScale = breakScale });

    }

}
