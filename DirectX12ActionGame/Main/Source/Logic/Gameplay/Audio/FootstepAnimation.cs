namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一つのClipで足が地面へ触れる秒を保持する。
/// </summary>
public sealed class FootstepAnimation {

    /// <summary>
    /// 接地時刻を対応させるClip名を取得または設定する。
    /// </summary>
    public string Clip { get; set; } = string.Empty;
    /// <summary>
    /// Clip先頭からの接地秒を昇順で取得または設定する。
    /// </summary>
    public float[] Contacts { get; set; } = [];

}
