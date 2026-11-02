namespace Seisei3DActionGame.Framework;

/// <summary>
/// Sceneの表示開始までに完了する必要がある準備状態を公開する。
/// </summary>
public interface IScenePreparation {

    /// <summary>
    /// この部品の初期準備が完了したかを取得する。
    /// </summary>
    bool IsPrepared { get; }

}
