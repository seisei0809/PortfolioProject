namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Cameraへ渡すImpulseの狭い設定契約。
/// </summary>
public interface ICameraEventData {

    /// <summary>
    /// Camera：効果を戻すまでの秒数を取得または設定する。
    /// </summary>
    float Duration { get; }
    /// <summary>
    /// Camera：Cameraの距離へ加える値を取得または設定する。負の値で寄る。
    /// </summary>
    float Distance { get; }
    /// <summary>
    /// Camera：Cameraの高さへ加える値を取得または設定する。
    /// </summary>
    float Height { get; }
    /// <summary>
    /// Camera：Cameraの横位置へ加える値を取得または設定する。
    /// </summary>
    float Side { get; }
    /// <summary>
    /// Camera：縦画角へ加える度数を取得または設定する。
    /// </summary>
    float Fov { get; }
    /// <summary>
    /// Camera / Fairy：揺れの振幅をメートルで取得または設定する。Fairyでは各妖精の到達時に揺らす。
    /// </summary>
    float Shake { get; }

}
