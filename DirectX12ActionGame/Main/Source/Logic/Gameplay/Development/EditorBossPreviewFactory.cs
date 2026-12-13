namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// エディタ側だけで、ゲームのボスと固有のプレビュー操作を結び付ける。
/// </summary>
internal static class EditorBossPreviewFactory {
    /// <summary>
    /// 固有の準備が必要なボスの型と生成処理を保持する。
    /// </summary>
    private static readonly Dictionary<Type, Func<BossController, string, EditorBossPreview>> factories = new() {
        [typeof(DragonBossController)] = (boss, idleClip) => new EditorDragonBossPreview((DragonBossController)boss, idleClip)
    };

    /// <summary>
    /// 個体の寿命に合わせたプレビュー操作を一つ生成する。
    /// </summary>
    /// <param name="boss">調整するボス</param>
    /// <param name="idleClip">地上で待機するときのClip名</param>
    /// <returns>登録があれば固有操作、なければ共通操作</returns>
    internal static EditorBossPreview Create(BossController boss, string idleClip) {

        return factories.TryGetValue(boss.GetType(), out var create) ? create(boss, idleClip) : new EditorBossPreview(boss, idleClip);

    }
    /// <summary>
    /// ゲームの攻撃とTimelineの登録を、設定の検証より先に済ませる。
    /// </summary>
    internal static void EnsureAttacksRegistered() {

        BossTimelineEvents.EnsureRegistered();
        DragonAttacks.EnsureRegistered();

    }

}
