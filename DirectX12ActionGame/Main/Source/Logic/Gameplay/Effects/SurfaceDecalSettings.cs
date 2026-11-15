using System.Collections.Immutable;
using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地面へ投影する跡の素材・大きさ・寿命を定義する。
/// </summary>
public sealed class SurfaceDecalSettings : IValidatable {

    /// <summary>
    /// 投影に使うMaterialのAsset Pathを取得する。
    /// </summary>
    public required string Material { get; init; }
    /// <summary>
    /// 等倍時の投影幅と奥行き（m）を取得する。
    /// </summary>
    public float Size { get; init; } = 4;
    /// <summary>
    /// 床面を含める投影箱の高さ（m）を取得する。
    /// </summary>
    public float ProjectionDepth { get; init; } = 0.4f;
    /// <summary>
    /// 跡を残す行動秒数を取得する。
    /// </summary>
    public float Lifetime { get; init; } = 2.5f;
    /// <summary>
    /// 現れ始めに使う秒数を取得する。
    /// </summary>
    public float FadeIn { get; init; } = 0.06f;
    /// <summary>
    /// 終わりのフェードに使う秒数を取得する。
    /// </summary>
    public float FadeOut { get; init; } = 0.8f;
    /// <summary>
    /// 同じ効果から生成できる最短の間隔を取得する。
    /// </summary>
    public float MinimumInterval { get; init; }
    /// <summary>
    /// 一度の衝撃から並べる跡の数。通常の衝撃は一つ、線状の衝撃は複数を指定する。
    /// </summary>
    public int Count { get; init; } = 1;
    /// <summary>
    /// 発生元の向きと倍率を基準にした、最初の跡の位置（m）。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0, 0, 0];
    /// <summary>
    /// 跡を一つ進めるたびに加える相対位置（m）。
    /// </summary>
    public ImmutableList<float> Step { get; init; } = [0, 0, 0];
    /// <summary>
    /// 跡を一つ進めるたびに加える、床面内の回転角（度）。
    /// </summary>
    public float YawStep { get; init; }

    /// <summary>
    /// 素材・大きさ・時間の条件を確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Material, path + ".material");
        SettingsValidation.Number(Size, path + ".size", 0, inclusiveMinimum: false);
        SettingsValidation.Number(ProjectionDepth, path + ".projectionDepth", 0, inclusiveMinimum: false);
        SettingsValidation.Number(Lifetime, path + ".lifetime", 0, inclusiveMinimum: false);
        SettingsValidation.Number(FadeIn, path + ".fadeIn", 0, Lifetime);
        SettingsValidation.Number(FadeOut, path + ".fadeOut", 0, Lifetime);
        SettingsValidation.Number(MinimumInterval, path + ".minimumInterval");
        SettingsValidation.Require(Count > 0, path + ".count", "跡の数には正の整数を指定してください。");
        SettingsValidation.Require(Offset is { Count: 3 } && Offset.All(float.IsFinite),
            path + ".offset", "跡の開始位置には三つの有限値を指定してください。");
        SettingsValidation.Require(Step is { Count: 3 } && Step.All(float.IsFinite),
            path + ".step", "跡の間隔には三つの有限値を指定してください。");
        SettingsValidation.Finite(YawStep, path + ".yawStep");

    }

    /// <summary>
    /// 指定した跡の、発生元からの相対位置を求める。
    /// </summary>
    /// <param name="index">0からCount未満の、並びの番号</param>
    /// <returns>発生元の右・上・前を軸にした位置（m）</returns>
    internal Vector3 OffsetAt(int index) => new(Offset[0] + Step[0] * index,
        Offset[1] + Step[1] * index, Offset[2] + Step[2] * index);

}
