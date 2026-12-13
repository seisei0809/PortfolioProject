using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 跳躍やQTEで使う闘技場の配置を保持する。
/// </summary>
public sealed class BossStageSettings : IValidatable {

    /// <summary>
    /// 闘技場の中心（WorldのXとZ）を取得または設定する。
    /// </summary>
    public float[] Center { get; set; } = [0.0f, 0.0f];
    /// <summary>
    /// 跳躍や演出の配置に使う闘技場の半径を取得または設定する。
    /// </summary>
    public float PlacementRadius { get; set; }
    /// <summary>
    /// 跳躍の着地点（XとZ）の一覧を取得または設定する。
    /// </summary>
    public List<float[]> LeapPoints { get; set; } = [];

    /// <summary>
    /// 水平な闘技場の中心を取得する。
    /// </summary>
    internal Vector3 CenterPosition => new(Center[0], 0.0f, Center[1]);

    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Center is { Length: 2 } && Center.All(float.IsFinite),
            path + ".center", "[x, z]を指定してください。");
        SettingsValidation.Number(PlacementRadius, path + ".placementRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(LeapPoints is { Count: > 0 } && LeapPoints.All(point => point is { Length: 2 } && point.All(float.IsFinite)),
            $"{path}.leapPoints", "[x, z]の一覧を指定してください。");

    }

}
