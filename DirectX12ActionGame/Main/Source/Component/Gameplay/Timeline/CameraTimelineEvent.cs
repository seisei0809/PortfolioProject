namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// CameraTimelineEventの型付きデータ。
/// </summary>
public sealed class CameraTimelineEvent : TimelineEvent, ICameraEventData {

    /// <summary>
    /// Camera：効果を戻すまでの秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; } = ICameraEventData.DefaultDuration;
    /// <summary>
    /// Camera：Cameraの距離へ加える値を取得または設定する。負の値で寄る。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// Camera：Cameraの高さへ加える値を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// Camera：Cameraの横位置へ加える値を取得または設定する。
    /// </summary>
    public float Side { get; set; }
    /// <summary>
    /// Camera：縦画角へ加える度数を取得または設定する。
    /// </summary>
    public float Fov { get; set; }
    /// <summary>
    /// Camera / Fairy：揺れの振幅をメートルで取得または設定する。Fairyでは各妖精の到達時に揺らす。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public CameraTimelineEvent() {

        Type = "camera";

    }

}
