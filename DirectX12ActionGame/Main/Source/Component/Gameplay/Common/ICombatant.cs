namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 具体Controllerへ依存せず必要な情報だけを提供する契約。
/// </summary>
public interface ICombatant {

    /// <summary>
    /// 陣営を取得する。
    /// </summary>
    int Team { get; }
    /// <summary>
    /// 生存状態を取得する。
    /// </summary>
    bool IsAlive { get; }
    /// <summary>
    /// 準備状態を取得する。
    /// </summary>
    bool IsRuntimeReady { get; }
    /// <summary>
    /// 練習用のHP固定を設定する。
    /// </summary>
    bool KeepHealth { get; set; }

    /// <summary>
    /// 戦闘状態を初期化する。
    /// </summary>
    void ResetCharacter();

}

