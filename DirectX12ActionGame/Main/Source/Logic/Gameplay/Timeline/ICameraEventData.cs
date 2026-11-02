namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Cameraへ渡すImpulseの狭い設定契約。
/// </summary>
public interface ICameraEventData {

    /// <summary>
    /// Cameraの効果を戻すまでの既定の秒数。CameraとFairyのイベントが共有する。
    /// </summary>
    const float DefaultDuration = 0.3f;

    /// <summary>
    /// Camera：効果を戻すまでの秒数を取得する。
    /// </summary>
    float Duration { get; }
    /// <summary>
    /// Camera：Cameraの距離へ加える値を取得する。負の値で寄る。
    /// </summary>
    float Distance { get; }
    /// <summary>
    /// Camera：Cameraの高さへ加える値を取得する。
    /// </summary>
    float Height { get; }
    /// <summary>
    /// Camera：Cameraの横位置へ加える値を取得する。
    /// </summary>
    float Side { get; }
    /// <summary>
    /// Camera：縦画角へ加える度数を取得する。
    /// </summary>
    float Fov { get; }
    /// <summary>
    /// Camera / Fairy：揺れの振幅をメートルで取得する。Fairyでは各妖精の到達時に揺らす。
    /// </summary>
    float Shake { get; }
    /// <summary>
    /// Cameraの座標を動かさず追加するController振動の強さを0から1で取得する。
    /// </summary>
    float Rumble => 0.0f;

}
