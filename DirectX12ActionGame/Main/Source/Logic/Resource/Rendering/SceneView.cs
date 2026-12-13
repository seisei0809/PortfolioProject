namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 場面を普通に描くか、照明の計算に使った値を色にして描くかを選ぶ。番号はCoreSceneViewと同じ。
/// </summary>
public enum SceneView {

    /// <summary>
    /// 普通に描く。
    /// </summary>
    Lit = 0,
    /// <summary>
    /// 素材の色だけを描く。
    /// </summary>
    BaseColor = 1,
    /// <summary>
    /// 面の向きを色にする。
    /// </summary>
    Normal = 2,
    /// <summary>
    /// カメラからの深さを明るさにする。
    /// </summary>
    Depth = 3,
    /// <summary>
    /// 影の当たり具合だけを描く。
    /// </summary>
    Shadow = 4,
    /// <summary>
    /// 影の段を色分けする。
    /// </summary>
    ShadowCascade = 5

}
