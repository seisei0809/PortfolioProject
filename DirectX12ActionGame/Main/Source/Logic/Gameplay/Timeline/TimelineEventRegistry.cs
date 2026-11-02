namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// イベント種類から読み込み型・検証・実行Commandを解決する登録表。
/// </summary>
internal static class TimelineEventRegistry {

    /// <summary>
    /// 登録されたHandlerを保持する。
    /// </summary>
    private static readonly Dictionary<string, ITimelineEventHandler> s_handlers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 追加のCommandを登録する。
    /// </summary>
    /// <param name = "handler">登録するTimelineイベントの処理担当</param>
    internal static void Register(ITimelineEventHandler handler) {

        if (handler is null || string.IsNullOrWhiteSpace(handler.Type) || !s_handlers.TryAdd(handler.Type, handler)) {

            throw new InvalidOperationException("タイムラインの処理が不正か、登録が重複しています。");

        }

    }
    /// <summary>
    /// 種類に対応するCommandを取得する。
    /// </summary>
    /// <param name = "type">イベントの種類名（JSONのtype）</param>
    /// <returns>Handler</returns>
    internal static ITimelineEventHandler Get(string type) => s_handlers.TryGetValue(type,
        out ITimelineEventHandler? handler) ? handler : throw new InvalidDataException($"未登録のタイムラインイベント形式です: {type}。指定できる値: {string.Join(", ", s_handlers.Keys)}");

    /// <summary>
    /// 標準のCommandを一度だけ登録する。
    /// </summary>
    static TimelineEventRegistry() {

        Register(new CameraEventHandler());
        Register(new SoundEventHandler());
        Register(new EffectEventHandler());
        Register(new EffekseerEventHandler());
        Register(new FaceEventHandler());
        Register(new FairyEventHandler());
        Register(new ScreenEffectEventHandler());

    }

}
