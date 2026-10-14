namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接近・攻撃の選び方を差し替えるStrategy。
/// </summary>
internal interface IAttackPattern {

    /// <summary>
    /// Playerに気付いているかを取得する。
    /// </summary>
    bool IsAware { get; }
    /// <summary>
    /// HUDの行動名を取得する。
    /// </summary>
    string DisplayName { get; }

    /// <summary>
    /// 距離と間隔で行動を選ぶ。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    void Tick(float deltaSeconds);

}
