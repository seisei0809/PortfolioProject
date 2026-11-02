namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の行動種類ごとの検証と実行を担当する。
/// </summary>
internal interface IFairyAction {

    /// <summary>
    /// 種類IDを取得する。
    /// </summary>
    string Id { get; }

    /// <summary>
    /// 種類固有の値を検証する。
    /// </summary>
    /// <param name = "value">イベント</param>
    /// <param name = "path">設定Path</param>
    void Validate(FairyTimelineEvent value, string path);
    /// <summary>
    /// 解決済みのサービスで行動を開始する。
    /// </summary>
    /// <param name = "service">攻撃サービス</param>
    /// <param name = "value">イベント</param>
    /// <param name = "context">実行情報</param>
    void Execute(FairyAttackService service, FairyTimelineEvent value, TimelineEventContext context);

}

