using System.Collections.Immutable;
using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターに付いて回る装飾の効果を一つ定義する。位置は体の右・上・前を軸にした相対位置。
/// </summary>
public sealed class AdornmentEffect : IValidatable {

    /// <summary>
    /// 再生するEffect FileのPack内Pathを取得する。効果自体がずっと続く作りであること。
    /// </summary>
    public required string Effect { get; init; }
    /// <summary>
    /// 足元からの相対位置（m）を取得する。右・上・前の順。骨を指定した時は骨からの相対位置。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0, 0, 0];
    /// <summary>
    /// 体の向きを基準にした追加の回転（度）を取得する。
    /// </summary>
    public ImmutableList<float> Rotation { get; init; } = [0, 0, 0];
    /// <summary>
    /// 全軸へ掛ける拡大率を取得する。
    /// </summary>
    public float Scale { get; init; } = 1.0f;
    /// <summary>
    /// 追従する骨の名前を取得する。空なら体の足元を基準にする。骨を持つモデルに替えた時に使う。
    /// </summary>
    public string Bone { get; init; } = string.Empty;
    /// <summary>
    /// ボスの段階（0始まり）がこの値以上の時だけ出す。ボス以外は常に出す。
    /// </summary>
    public int FromStage { get; init; }

    /// <summary>
    /// 効果のPath・位置・回転・倍率を確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Require(Offset is { Count: 3 } && Offset.All(float.IsFinite), path + ".offset", "相対位置には三つの有限値を指定してください。");
        SettingsValidation.Require(Rotation is { Count: 3 } && Rotation.All(float.IsFinite), path + ".rotation", "回転には三つの有限値を指定してください。");
        SettingsValidation.Number(Scale, path + ".scale", 0, inclusiveMinimum: false);
        SettingsValidation.Require(FromStage >= 0, path + ".fromStage", "0以上を指定してください。");

    }
    /// <summary>
    /// 相対位置を右・上・前の値で返す。
    /// </summary>
    /// <returns>右・上・前の相対位置（m）</returns>
    internal Vector3 LocalOffset() => new(Offset[0], Offset[1], Offset[2]);

}
