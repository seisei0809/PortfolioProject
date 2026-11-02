namespace Seisei3DActionGame.Application;

/// <summary>
/// メニュー背景の1カットの位置と尺を保持する。
/// </summary>
internal sealed class PreviewShot {

    /// <summary>
    /// カットの秒数を取得または設定する。
    /// </summary>
    public float Seconds { get; set; } = 12;
    /// <summary>
    /// 開始時の視点を取得または設定する。
    /// </summary>
    public float[] EyeStart { get; set; } = [0, 1, 2];
    /// <summary>
    /// 終了時の視点を取得または設定する。
    /// </summary>
    public float[] EyeEnd { get; set; } = [0, 1, 2];
    /// <summary>
    /// 開始時の注視点を取得または設定する。
    /// </summary>
    public float[] LookStart { get; set; } = [0, 1, 0];
    /// <summary>
    /// 終了時の注視点を取得または設定する。
    /// </summary>
    public float[] LookEnd { get; set; } = [0, 1, 0];
    /// <summary>
    /// 垂直画角を取得または設定する。
    /// </summary>
    public float Fov { get; set; } = 45;

}
