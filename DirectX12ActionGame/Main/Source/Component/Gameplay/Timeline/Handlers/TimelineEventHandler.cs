namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 型確認と共通検証をTemplate Methodにしたイベント処理。
/// </summary>
/// <typeparam name = "T">型付きデータ</typeparam>
internal abstract class TimelineEventHandler<T> : ITimelineEventHandler where T : TimelineEvent {

    /// <summary>
    /// 種類IDを取得する。
    /// </summary>
    public abstract string Type { get; }
    /// <summary>
    /// 型付きData型を取得する。
    /// </summary>
    public System.Type DataType => typeof(T);
    /// <summary>
    /// 共通値を検証して型ごとの検証へ進む。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "duration">行動または演出が継続する秒数</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void Validate(TimelineEvent value, float? duration, string path) {

        SettingsValidation.Require(value is T, path, $"Invalid timeline event {Type}");
        T typed = (T)value;
        SettingsValidation.Finite(value.Time, $"{path}.time");
        SettingsValidation.Require(duration is null || (value.Time >= 0.0f && value.Time <= duration.Value), $"{path}.time", "must be within the action duration");
        SettingsValidation.NotNull(value.FinalEvents, $"{path}.finalEvents", "final events required");
        SettingsValidation.Require(!value.FinalEvents.Any(e => e is IDamageReferencingEvent), $"{path}.finalEvents", "damage-referencing events are not allowed here");

        ValidateData(typed, path);

    }
    /// <summary>
    /// 型付きの処理へ実行を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    public void Execute(TimelineEventContext context, TimelineEvent value) => ExecuteData(context, (T)value);

    /// <summary>
    /// 種類ごとの実数項目が有限であることを、JSONのPath付きで検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "values">項目名と検証する値の組</param>
    protected static void RequireFinite(string path, params (string Name, float Value)[] values) {

        foreach ((string name, float number) in values) {

            SettingsValidation.Require(float.IsFinite(number), path + "." + name, "finite number required");

        }

    }
    /// <summary>
    /// 種類に固有の値を検証する。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected abstract void ValidateData(T value, string path);
    /// <summary>
    /// 種類に固有の処理を実行する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected abstract void ExecuteData(TimelineEventContext context, T value);

}
