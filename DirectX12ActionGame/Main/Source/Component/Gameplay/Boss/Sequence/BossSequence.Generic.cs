namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出対象を最初の使用時に一度だけ解決し、専用のボス型で派生部品へ渡す。
/// </summary>
/// <typeparam name="TBoss">この演出を使えるボスの型</typeparam>
public abstract class BossSequence<TBoss> : BossSequence where TBoss : BossController {

    /// <summary>
    /// 同じGameObjectから取得した対象。部品の寿命の間は変わらない。
    /// </summary>
    private TBoss? _boss;

    /// <summary>
    /// 対象を取得する。異なるボスへ付けた場合は最初の使用時に構成エラーを通知する。
    /// </summary>
    protected TBoss Boss => _boss ??= GameObject.RequireComponent<TBoss>(
        $"{GetType().Name}は同じGameObjectに{typeof(TBoss).Name}が必要です。");

}
