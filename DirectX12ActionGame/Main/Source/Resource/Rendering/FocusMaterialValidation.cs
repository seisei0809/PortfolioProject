namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Actor演出Materialの共通係数を起動時に検証する。
/// </summary>
internal static class FocusMaterialValidation {

    /// <summary>
    /// 時間・粒度・輪郭・色の不正値をShaderへ渡さない。
    /// </summary>
    /// <param name = "material">検証するMaterial</param>
    internal static void Validate(Material material) {

        foreach (string name in new[] {

            "DiffuseColor",
            "EmissiveColor",
            "SpecularColor",
            "AmbientColor"

        }

        ) {

            if (!material.Parameters.TryGetValue(name, out float[]? values) || values.Length != 4 || values.Any(v => !float.IsFinite(v) || v < 0)) {

                throw new InvalidDataException($"Invalid focus Material {name}: {material.AssetPath}");

            }

        }

        float[] grain = material.Parameters["SpecularColor"];
        float[] motion = material.Parameters["AmbientColor"];
        if (!material.InheritSurface || !material.OpaqueSurfaceOnly || grain.Any(v => v <= 0) || motion[1] <= 0 || motion[3] > 1 || material.Parameters["DiffuseColor"][3] > 1 || material.BlendMode == MaterialBlendMode.Opaque) {

            throw new InvalidDataException($"Invalid focus grain / rim / blend: {material.AssetPath}");

        }

        foreach (string name in new[] {

            "CustomFloat1",
            "CustomFloat2",
            "CustomFloat3"

        }

        ) {

            if (!material.Parameters.TryGetValue(name, out float[]? values) || values.Length != 1 || !float.IsFinite(values[0]) || values[0] < 0 || values[0] > 1) {

                throw new InvalidDataException($"Invalid focus surface coefficient {name}: {material.AssetPath}");

            }

        }

        foreach (string name in new[] {

            "Shininess",
            "ShadowThreshold",
            "ShadowSmoothness",
            "SpecularStrength"

        }

        ) {

            if (!material.Parameters.TryGetValue(name, out float[]? values) || values.Length != 1 || !float.IsFinite(values[0]) || values[0] < 0 || (name != "ShadowThreshold" && values[0] > 1)) {

                throw new InvalidDataException($"Invalid focus coefficient {name}: {material.AssetPath}");

            }

        }

    }

}
