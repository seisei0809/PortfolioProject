namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Clipの印で鳴る単発音、またはClip内の区間だけ維持する音を指定する。
/// </summary>
public sealed class AnimationSoundTrack {

    /// <summary>
    /// 対象のClipを取得または設定する。
    /// </summary>
    public string Clip { get; set; } = string.Empty;
    /// <summary>
    /// 共通の音の登録名を取得または設定する。
    /// </summary>
    public string Cue { get; set; } = string.Empty;
    /// <summary>
    /// 単発音を鳴らすClip内秒を取得または設定する。
    /// </summary>
    public float[] Times { get; set; } = [];
    /// <summary>
    /// 区間音を開始するClip内秒を取得または設定する。
    /// </summary>
    public float Start { get; set; }
    /// <summary>
    /// Clipの指定区間で所有者付きの音を維持するかを取得または設定する。
    /// </summary>
    public bool Sustain { get; set; }
    /// <summary>
    /// 区間音を止めるClip内秒を取得または設定する。0なら区間音を使わない。
    /// </summary>
    public float End { get; set; }
    /// <summary>
    /// 単発音を実際の水平移動中だけ鳴らすかを取得または設定する。
    /// </summary>
    public bool RequireMovement { get; set; }

}
