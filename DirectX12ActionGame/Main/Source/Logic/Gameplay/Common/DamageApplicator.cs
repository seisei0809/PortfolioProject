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
        float stagger = 0, bool flinch = true, float breakScale = 1.0f) => ApplyWithBreak(source, target, damage, knockback,
            hitStop, stagger, flinch, breakScale, null);
    /// <summary>
    /// スキルの共通設定から崩しの基準を解決し、通常の命中受付へ渡す。
    /// </summary>
    /// <param name="owner">スキルの実行文脈</param>
    /// <param name="settings">スキルの設定</param>
    /// <param name="target">命中先</param>
    /// <param name="damage">HPダメージ</param>
    /// <param name="hitStop">命中停止時間</param>
    /// <param name="stagger">強制怯み時間</param>
    /// <param name="powerRatio">最大を1とする溜め割合。通常のスキルは1</param>
    /// <param name="flinch">通常怯みを許可するか。継続ダメージはfalse</param>
    /// <returns>ダメージを受け付けたか</returns>
    internal static bool ApplySkill(PlayerSkillContext owner, SkillSettings settings, Character target,
        float damage, float hitStop, float stagger = 0.0f, float powerRatio = 1.0f, bool flinch = true) => ApplyWithBreak(owner.Combat.Source, target, damage, Vector3.Zero,
            hitStop, stagger, flinch, breakScale: settings.Break.ScaleFor(damage, owner.Combat.Damage), breakGain: settings.Break.GaugeFor(powerRatio));

    /// <summary>
    /// 攻撃の命中情報を作り、相手の共通受付へ渡す。
    /// </summary>
    /// <param name="source">攻撃元</param>
    /// <param name="target">命中先</param>
    /// <param name="damage">HPダメージ</param>
    /// <param name="knockback">吹き飛ばし</param>
    /// <param name="hitStop">命中停止時間</param>
    /// <param name="stagger">強制怯み時間</param>
    /// <param name="flinch">通常怯みを許可するか</param>
    /// <param name="breakScale">ダメージ比例式の倍率</param>
    /// <param name="breakGain">補正を受けない固定量。nullなら通常の計算</param>
    /// <returns>ダメージを受け付けたか</returns>
    private static bool ApplyWithBreak(Character source, Character target, float damage, Vector3 knockback, float hitStop,
        float stagger, bool flinch, float breakScale, float? breakGain) => target.ReceiveDamage(new DamageInfo {
            Source = source, Damage = damage, Knockback = knockback, HitStop = hitStop, Stagger = stagger,
            Flinch = flinch, BreakScale = breakScale, BreakGain = breakGain
        });

}
