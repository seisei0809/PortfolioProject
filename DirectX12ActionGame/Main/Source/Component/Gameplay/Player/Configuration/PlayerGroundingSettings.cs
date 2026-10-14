using System.Text.Json.Serialization;
using Seisei3DActionGame.Data;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 素材の共通接地面とRootの横ずれを、論理位置へ合わせるための設定。
/// </summary>
public sealed class PlayerGroundingSettings : IValidatable {

    /// <summary>
    /// 素材の共通接地面の正規化済みModel空間Yを取得または設定する。足の関節位置ではなく靴底の基準面。
    /// </summary>
    [JsonRequired]
    public float ReferenceGroundHeight { get; set; }
    /// <summary>
    /// 水平移動を打ち消すRoot Node名を取得または設定する。空なら水平方向は補正しない。
    /// </summary>
    public string RootNode { get; set; } = string.Empty;
    /// <summary>
    /// 乗る演出などの追加高さを目標へ近づける速さを取得または設定する。大きいほど速い。
    /// </summary>
    public float OffsetSharpness { get; set; } = 18.0f;

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: ReferenceGroundHeight, path: path + ".referenceGroundHeight", minimum: float.NegativeInfinity);
        Require(RootNode is not null, path + ".rootNode", "text required");
        Number(value: OffsetSharpness, path: path + ".offsetSharpness", inclusiveMinimum: false);

    }

}
