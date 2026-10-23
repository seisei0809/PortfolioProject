using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボス用HUDの部品の基底。ボスの表示用の状態（BossStatusSnapshot）だけを毎Frame受け取って表示を更新する。
/// 体力ゲージ、Breakゲージ、名前、せめぎあいの表示などは、この基底を継承したComponentをSceneへ置いて足す。
/// </summary>
public abstract class BossHudPart : Component {

    /// <summary>
    /// 表示するボスのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;

    /// <summary>
    /// 表示するボスを保持する。
    /// </summary>
    private BossController? _boss;

    /// <summary>
    /// 表示するボスを取得する。ボスの準備が終わった後のFrameでだけ使う。
    /// </summary>
    protected BossController? Boss => _boss;

    /// <summary>
    /// ボスを解決し、派生側の初期化を呼ぶ。
    /// </summary>
    public override void Start() {

        _boss = boss.RequireComponent<BossController>($"{GetType().Name}.boss must have a BossController.");
        OnStart();

    }
    /// <summary>
    /// ボスの行動が終わった後の状態を読み、表示を更新する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_boss is null || !_boss.IsRuntimeReady) {

            return;

        }

        Refresh(_boss.StatusPresenter.CreateSnapshot(), deltaSeconds);

    }

    /// <summary>
    /// GameObjectから指定のComponentを取得する。無ければSceneの設定の誤りとして例外にする。
    /// </summary>
    /// <typeparam name="T">取得するComponentの型</typeparam>
    /// <param name="gameObject">部品を持つGameObject</param>
    /// <param name="fieldName">検証エラーに表示するJSON Field名</param>
    /// <returns>取得したComponent</returns>
    protected T Require<T>(GameObject? gameObject, string fieldName)
        where T : Component => gameObject.RequireComponent<T>($"{GetType().Name}.{fieldName} must have a {typeof(T).Name}.");

    /// <summary>
    /// 派生側の初期化を行う。表示部品の参照を解決する。
    /// </summary>
    internal abstract void OnStart();
    /// <summary>
    /// 表示を更新する。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal abstract void Refresh(BossStatusSnapshot status, float deltaSeconds);

}
