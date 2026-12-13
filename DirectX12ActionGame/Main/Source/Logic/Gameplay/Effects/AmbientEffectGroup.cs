using System.Collections.Immutable;
using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じ効果を同じ倍率で置く、ステージの常時の効果の一組。篝火の炎などを位置の一覧から並べる。
/// </summary>
public sealed class AmbientEffectGroup : IValidatable {

    /// <summary>
    /// 再生するEffect FileのPack内Pathを取得する。効果自体がずっと続く作りであること。
    /// </summary>
    public required string Effect { get; init; }
    /// <summary>
    /// 全軸へ掛ける拡大率を取得する。
    /// </summary>
    public float Scale { get; init; } = 1.0f;
    /// <summary>
    /// 各地点で鳴らすループ音の識別子を取得する。空なら音を出さない。
    /// </summary>
    public string Sound { get; init; } = string.Empty;
    /// <summary>
    /// 置くWorld位置（m）の一覧を取得する。各要素はx・y・zの三つの値。
    /// </summary>
    public ImmutableList<ImmutableList<float>> Points { get; init; } = [];

    /// <summary>
    /// 効果のPath・倍率・位置を確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.NotNull(Sound, path + ".sound", "効果音の識別子を指定してください。");
        SettingsValidation.Number(Scale, path + ".scale", 0, inclusiveMinimum: false);
        SettingsValidation.Require(Points.Count > 0, path + ".points", "置く位置を一つ以上指定してください。");
        for (int index = 0; index < Points.Count; ++index) {

            SettingsValidation.Require(Points[index] is { Count: 3 } && Points[index].All(float.IsFinite),
                $"{path}.points[{index}]", "位置には三つの有限値を指定してください。");

        }

    }
    /// <summary>
    /// 指定した番号の位置を返す。
    /// </summary>
    /// <param name="index">0からPoints.Count未満の番号</param>
    /// <returns>World位置（m）</returns>
    internal Vector3 PointAt(int index) => new(Points[index][0], Points[index][1], Points[index][2]);

}
