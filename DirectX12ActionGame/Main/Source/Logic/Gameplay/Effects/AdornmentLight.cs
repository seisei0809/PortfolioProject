using System.Collections.Immutable;
using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターに付いて回る光を一つ定義する。Sceneに置いた光源を、体の相対位置へ毎Frame動かして揺らめかせる。
/// </summary>
public sealed class AdornmentLight : IValidatable {

    /// <summary>
    /// 足元からの相対位置（m）を取得する。右・上・前の順。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0, 0, 0];
    /// <summary>
    /// 追従する骨の名前を取得する。空なら体の足元を基準にする。
    /// </summary>
    public string Bone { get; init; } = string.Empty;
    /// <summary>
    /// 明るさの揺らぎの大きさ（0〜1）を取得する。0なら一定。
    /// </summary>
    public float Flicker { get; init; }
    /// <summary>
    /// 揺らぎの速さ（1秒あたりの回数の目安）を取得する。
    /// </summary>
    public float FlickerSpeed { get; init; } = 3.0f;

    /// <summary>
    /// 位置と揺らぎの値を確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(Offset is { Count: 3 } && Offset.All(float.IsFinite), path + ".offset", "相対位置には三つの有限値を指定してください。");
        SettingsValidation.Number(Flicker, path + ".flicker", 0, 1);
        SettingsValidation.Number(FlickerSpeed, path + ".flickerSpeed", 0);

    }
    /// <summary>
    /// 相対位置を右・上・前の値で返す。
    /// </summary>
    /// <returns>右・上・前の相対位置（m）</returns>
    internal Vector3 LocalOffset() => new(Offset[0], Offset[1], Offset[2]);

}
