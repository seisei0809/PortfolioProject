using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスと同じGameObjectへ付け、登場・区切り・QTE・撃破などの演出をボスの代わりに進める部品の基底。
/// BossControllerは必要になった時にこの部品を探して状態を受け取り、部品が無ければ共通の既定動作を使う。
/// 部品を外す・無効にすると、次に探した時から使われなくなる。
/// </summary>
public abstract class BossSequence : Component {

    /// <summary>
    /// 演出を進めるボスを保持する。最初に使う時に同じGameObjectから取得する。
    /// </summary>
    private BossController? _boss;

    /// <summary>
    /// この部品を今使えるかを取得する。GameObjectと部品の両方が有効な時だけtrue。
    /// ボスの開始時（この部品自身のStartより前）にも最後の区切りのHPを読むため、開始済みかは条件にしない。
    /// </summary>
    internal bool CanRun => Enabled && GameObject.ActiveInHierarchy;
    /// <summary>
    /// 演出を進める状態を取得する。ボスはこの状態へ切り替えて部品へ任せる。
    /// </summary>
    internal abstract IBossState State { get; }
    /// <summary>
    /// 同じGameObjectのボスを取得する。
    /// </summary>
    protected BossController Boss => _boss ??= GameObject.RequireComponent<BossController>(
        $"{GetType().Name}は同じGameObjectにBossControllerが必要です。");

}
