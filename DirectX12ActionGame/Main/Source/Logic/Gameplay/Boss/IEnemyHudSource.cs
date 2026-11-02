namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 敵の種類に依存せず、共通HUDへ表示する状態を返す。
/// </summary>
internal interface IEnemyHudSource {

    /// <summary>
    /// 表示状態を取得できるまで初期化が済んだかを取得する。
    /// </summary>
    bool IsHudReady { get; }
    /// <summary>
    /// 表示対象が非表示でも、ロード中に準備できるHPの段階数を取得する。
    /// </summary>
    int HealthStageCount { get; }
    /// <summary>
    /// 通常HUDを隠して黒帯を出す演出中かを取得する。
    /// </summary>
    bool Cinematic { get; }
    /// <summary>
    /// 現在のHPとデバフなど、表示専用の状態を返す。
    /// </summary>
    /// <returns>敵の表示用の状態</returns>
    BossStatusSnapshot GetHudStatus();

}
