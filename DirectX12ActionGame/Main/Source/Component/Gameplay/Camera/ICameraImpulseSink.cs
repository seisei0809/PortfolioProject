namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineや妖精から、Cameraへ一時的な寄り・画角・揺れの演出を渡すための狭い契約。
/// 送り手はCameraの位置や向きの計算を知らなくてよい。
/// </summary>
public interface ICameraImpulseSink {

    /// <summary>
    /// TimelineのCameraイベントを一時的な演出として追加する。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    void Play(ICameraEventData timelineEvent);

}
