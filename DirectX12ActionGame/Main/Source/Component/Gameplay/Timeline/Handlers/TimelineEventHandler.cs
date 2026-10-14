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
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "duration">行動または演出が継続する秒数</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void Validate(TimelineEvent value, float? duration, string path) {

        if (value is not T typed || !float.IsFinite(value.Time) || (duration is not null && (value.Time < 0.0f || value.Time > duration)) || value.FinalEvents is null || value.FinalEvents.Any(e => e is IDamageReferencingEvent)) {

            throw new InvalidDataException($"Invalid timeline event {Type}: {path}");

        }

        foreach (System.Reflection.PropertyInfo property in typed.GetType().GetProperties()) {

            if (property.PropertyType == typeof(float) && !float.IsFinite((float)property.GetValue(typed)!)) {

                throw new InvalidDataException($"Non-finite {Type}.{property.Name}: {path}");

            }

        }

        ValidateData(typed, path);

    }
    /// <summary>
    /// 型付きの処理へ実行を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    public void Execute(TimelineEventContext context, TimelineEvent value) => ExecuteData(context, (T)value);

    /// <summary>
    /// 種類に固有の値を検証する。
    /// </summary>
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected abstract void ValidateData(T value, string path);
    /// <summary>
    /// 種類に固有の処理を実行する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected abstract void ExecuteData(TimelineEventContext context, T value);

}
