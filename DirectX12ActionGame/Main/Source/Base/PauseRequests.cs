namespace Seisei3DActionGame.Framework;

/// <summary>
/// 所有者ごとの停止要求を保持し、すべてが解除されるまで停止を維持する。
/// </summary>
public sealed class PauseRequests {

    /// <summary>
    /// 停止を要求している所有者を参照の同一性で保持する。
    /// </summary>
    private readonly HashSet<object> owners = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// 一つでも停止要求が残っているかを取得する。
    /// </summary>
    public bool IsPaused => owners.Count > 0;
    /// <summary>
    /// 最初の停止要求または最後の解除で、停止状態の変化を通知する。
    /// </summary>
    public event Action<bool>? Changed;

    /// <summary>
    /// この所有者の停止要求だけを追加または解除する。
    /// </summary>
    /// <param name="owner">要求の生存期間を管理する所有者</param>
    /// <param name="paused">停止を要求するならtrue</param>
    public void Set(object owner, bool paused) {

        ArgumentValidation.NotNull(owner);
        bool before = IsPaused;
        if (paused) {

            owners.Add(owner);

        }
        else {

            owners.Remove(owner);

        }
        if (before != IsPaused) {

            Changed?.Invoke(IsPaused);

        }

    }
    /// <summary>
    /// 終了した所有者の停止要求だけを解除する。
    /// </summary>
    /// <param name="owner">終了する所有者</param>
    public void Release(object owner) => Set(owner, false);

}
