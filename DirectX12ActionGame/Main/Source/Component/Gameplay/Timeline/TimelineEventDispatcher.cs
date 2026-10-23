namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// イベント種類を解決し、不変の発火情報とサービス取得口だけをHandlerへ渡す。
/// </summary>
internal sealed class TimelineEventDispatcher {

    /// <summary>
    /// イベントの所有者を保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// 組立側から渡されたサービス取得口を保持する。
    /// </summary>
    private readonly TimelineEventServices _services;

    /// <summary>
    /// 所有者と取得口だけを接続する。新しいサービスは登録側へ足す。
    /// </summary>
    /// <param name = "owner">所有者</param>
    /// <param name = "services">サービス取得口</param>
    internal TimelineEventDispatcher(Character owner, TimelineEventServices services) {

        _owner = owner;
        _services = services;

    }

    /// <summary>
    /// イベントのtypeに対応するHandlerへ実行時情報を渡す。
    /// </summary>
    /// <param name = "dispatch">呼び出し時に固定した実行情報</param>
    public void Dispatch(TimelineDispatch dispatch) {

        // 実行情報はそのまま保持し、種類に対応するHandlerへ渡す。
        TimelineEventContext context = new(_owner, _services, dispatch);
        TimelineEventRegistry.Get(dispatch.TimelineEvent.Type).Execute(context, dispatch.TimelineEvent);

    }

}
