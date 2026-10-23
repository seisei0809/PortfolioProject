namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// イベントの型・検証・実行を登録するCommand契約。
/// </summary>
internal interface ITimelineEventHandler {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    string Type { get; }
    /// <summary>
    /// 読み込むData型を取得する。
    /// </summary>
    Type DataType { get; }

    /// <summary>
    /// データを実行前に検証する。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "duration">行動または演出が継続する秒数</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    void Validate(TimelineEvent value, float? duration, string path);
    /// <summary>
    /// 不変の実行Contextからイベントを実行する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    void Execute(TimelineEventContext context, TimelineEvent value);

}
