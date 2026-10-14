namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 妖精の発光を保護する画面Materialの閾値を検証する。
/// </summary>
internal static class JustDodgeScreenValidation {

    /// <summary>
    /// smoothstepの両端が一致しないように閾値の欠落・範囲を拒否する。
    /// </summary>
    /// <param name = "material">画面効果のMaterial</param>
    internal static void Validate(Material material) {

        foreach (string name in new[] {

            "SpecularStrength",
            "CustomFloat1"

        }

        ) {

            if (!material.Parameters.TryGetValue(name, out float[]? values) || values.Length != 1 || !float.IsFinite(values[0]) || values[0] < 0 || values[0] >= 1) {

                throw new InvalidDataException($"Highlight protection needs {name} in [0,1): {material.AssetPath}");

            }

        }

    }

}
