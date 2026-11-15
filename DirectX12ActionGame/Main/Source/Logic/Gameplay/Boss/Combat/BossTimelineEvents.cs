namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボス専用のTimelineイベント処理を共有の登録表へ一度だけ加える。
/// </summary>
internal static class BossTimelineEvents {

    /// <summary>
    /// 登録の排他に使う鍵を保持する。
    /// </summary>
    private static readonly object s_gate = new();
    /// <summary>
    /// ボス専用の処理を登録済みかどうかを保持する。
    /// </summary>
    private static bool s_registered;

    /// <summary>
    /// ボスのTimelineを読む前に、ボス専用の処理を登録表へ加える。二回目以降は何もしない。
    /// </summary>
    internal static void EnsureRegistered() {

        lock (s_gate) {

            if (s_registered) {

                return;

            }

            TimelineEventRegistry.Register(new StrikeEventHandler());
            TimelineEventRegistry.Register(new ProjectileEventHandler());
            s_registered = true;

        }

    }

}
