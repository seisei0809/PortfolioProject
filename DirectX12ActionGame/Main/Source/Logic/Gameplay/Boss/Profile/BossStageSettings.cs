using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 闘技場の設定。跳躍の着地点をWorldのXZ座標で持つ。
/// </summary>
public sealed class BossStageSettings : IValidatable {

    /// <summary>
    /// 跳躍の着地点（XとZ）の一覧を取得または設定する。
    /// </summary>
    public List<float[]> LeapPoints { get; set; } = [];
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(LeapPoints is { Count: > 0 } && LeapPoints.All(point => point is { Length: 2 } && point.All(float.IsFinite)),
            $"{path}.leapPoints", "[x, z]の一覧を指定してください。");

    }

}
