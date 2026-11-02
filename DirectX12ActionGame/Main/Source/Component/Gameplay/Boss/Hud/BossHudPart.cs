using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
    /// ボス用HUDの部品の基底。共通HUDが取得した表示状態（BossStatusSnapshot）を受け取って表示を更新する。
/// 体力ゲージ、Breakゲージ、名前、せめぎあいの表示などは、この基底を継承したComponentをSceneへ置いて足す。
/// </summary>
public abstract class BossHudPart : Component {

    /// <summary>
    /// 接続済みの共通HUDを使い、派生側の表示を初期化する。
    /// </summary>
    public override void Start() {

        OnStart();

    }
    /// <summary>
    /// GameObjectから指定のComponentを取得する。無ければSceneの設定の誤りとして例外にする。
    /// </summary>
    /// <typeparam name="T">取得するComponentの型</typeparam>
    /// <param name="gameObject">部品を持つGameObject</param>
    /// <param name="fieldName">検証エラーに表示するJSON Field名</param>
    /// <returns>取得したComponent</returns>
    protected T Require<T>(GameObject? gameObject, string fieldName)
        where T : Component => gameObject.RequireComponent<T>($"{GetType().Name}.{fieldName}には{typeof(T).Name}が必要です。");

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
