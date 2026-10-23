namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 再戦時に自分の状態を初期へ戻す部品の契約。Startで登録し、OnDestroyで解除する。
/// 戻す順序は小さいRestartOrderから、同じ順序なら登録順に行う。
/// </summary>
internal interface ICombatRestartable {

    /// <summary>
    /// 再戦時に戻す順序を取得する。小さいほど先に戻す。
    /// </summary>
    int RestartOrder { get; }

    /// <summary>
    /// 再戦時に自分の状態を初期へ戻す。
    /// </summary>
    void RestartCombat();

}
