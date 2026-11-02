using System.Text.Json;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着弾Particleの軌道半径を、同じ拡大率の球判定へ共有する。
/// </summary>
internal static class ParticleImpactRadius {

    /// <summary>
    /// Particleの全状態の開始・終了半径から最大の広がりを取得する。
    /// </summary>
    /// <param name="assets">Particleの読込口</param>
    /// <param name="path">範囲を共有するParticleのPath</param>
    /// <returns>拡大倍率1の時の最大軌道半径</returns>
    internal static float Measure(AssetManager assets, string path) {

        using JsonDocument document = JsonDocument.Parse(assets.ReadText(path));
        float radius = 0;
        foreach (JsonElement state in document.RootElement.GetProperty("states").EnumerateArray()) {

            if (state.TryGetProperty("radius", out JsonElement start)) {

                radius = Math.Max(radius, start.GetSingle());

            }
            if (state.TryGetProperty("radiusTo", out JsonElement end)) {

                radius = Math.Max(radius, end.GetSingle());

            }

        }
        SettingsValidation.Number(radius, path + ".impactRadius", 0, inclusiveMinimum: false);
        return radius;

    }

}
