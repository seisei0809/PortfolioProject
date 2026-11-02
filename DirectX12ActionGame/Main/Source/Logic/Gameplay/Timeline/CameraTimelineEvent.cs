namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// CameraTimelineEventの型付きデータ。
/// </summary>
public sealed class CameraTimelineEvent : TimelineEvent, ICameraEventData {

    /// <summary>
    /// Camera：効果を戻すまでの秒数を取得する。
    /// </summary>
    public float Duration { get; init; } = ICameraEventData.DefaultDuration;
    /// <summary>
    /// Camera：Cameraの距離へ加える値を取得する。負の値で寄る。
    /// </summary>
    public float Distance { get; init; }
    /// <summary>
    /// Camera：Cameraの高さへ加える値を取得する。
    /// </summary>
    public float Height { get; init; }
    /// <summary>
    /// Camera：Cameraの横位置へ加える値を取得する。
    /// </summary>
    public float Side { get; init; }
    /// <summary>
    /// Camera：縦画角へ加える度数を取得する。
    /// </summary>
    public float Fov { get; init; }
    /// <summary>
    /// Camera / Fairy：揺れの振幅をメートルで取得する。Fairyでは各妖精の到達時に揺らす。
    /// </summary>
    public float Shake { get; init; }
    /// <summary>
    /// 座標の揺れから独立したController振動の強さを0から1で取得する。
    /// </summary>
    public float Rumble { get; init; }
    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public CameraTimelineEvent() {

        Type = "camera";

    }

}
