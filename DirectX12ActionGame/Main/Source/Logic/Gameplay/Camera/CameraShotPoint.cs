using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被写体からの距離・横ずれ・高さ・画角を保持する。
/// </summary>
public sealed class CameraShotPoint : IValidatable {

    /// <summary>
    /// 注視点から離れる距離（m）を取得または設定する。負の値は注視点を挟んで反対側になる。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// 注視点の正面から横へずらす距離（m）を取得または設定する。
    /// </summary>
    public float Side { get; set; }
    /// <summary>
    /// 注視点からの高さ（m）を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 縦画角（度）を取得または設定する。
    /// </summary>
    public float FieldOfView { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Distance, $"{path}.distance", float.NegativeInfinity);
        SettingsValidation.Require(MathF.Abs(Distance) + MathF.Abs(Side) > 0.0f, path, "distanceとsideの両方を0にはできません。");
        SettingsValidation.Number(Side, $"{path}.side", float.NegativeInfinity);
        SettingsValidation.Number(Height, $"{path}.height", float.NegativeInfinity);
        SettingsValidation.Number(FieldOfView, $"{path}.fieldOfView", 20.0f, 100.0f);

    }

}
