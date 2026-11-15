namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンだけが使う独自の攻撃の種類を、共通の攻撃の登録表へ一度だけ加える。Profileを読む前に呼ぶ。
/// </summary>
internal static class DragonAttacks {

    /// <summary>
    /// 登録の排他に使う鍵を保持する。
    /// </summary>
    private static readonly object s_gate = new();
    /// <summary>
    /// 登録済みかどうかを保持する。
    /// </summary>
    private static bool s_registered;

    /// <summary>
    /// 急降下と小さな噴火の種類を登録する。二回目以降は何もしない。
    /// </summary>
    internal static void EnsureRegistered() {

        lock (s_gate) {

            if (s_registered) {

                return;

            }

            BossAttackRegistry.Register<DragonBossController>("dragonDive", (owner, settings) => new DragonDiveAttack(owner, settings), DragonDiveAttack.Validate);
            BossAttackRegistry.Register<DragonBossController>("dragonMeteorVolley", (owner, settings) => new DragonMeteorVolleyAttack(owner, settings), DragonMeteorVolleyAttack.Validate);
            BossAttackRegistry.Register<DragonBossController>("dragonCharge", (owner, settings) => new DragonChargeAttack(owner, settings), DragonChargeAttack.Validate);
            BossAttackRegistry.Register<DragonBossController>("dragonCaldera", (owner, settings) => new DragonCalderaAttack(owner, settings), DragonCalderaAttack.Validate,
                (owner, settings) => owner.PrepareCaldera(DragonCalderaSettings.Load(owner, settings.Settings)));
            BossAttackRegistry.Register<DragonBossController>("dragonStrafeBreath", (owner, settings) => new DragonStrafeBreathAttack(owner, settings), DragonStrafeBreathAttack.Validate);
            s_registered = true;

        }

    }

}
