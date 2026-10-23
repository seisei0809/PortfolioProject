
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

            SettingsValidation.Require(material.Parameters.TryGetValue(name, out float[]? values) && values.Length == 4 && values.All(v => float.IsFinite(v) && v >= 0), $"{material.AssetPath}.{name}", "four finite non-negative color values required");

        }

        float[] grain = material.Parameters["SpecularColor"];
        float[] motion = material.Parameters["AmbientColor"];
        SettingsValidation.Require(material.InheritSurface, material.AssetPath, "inheritSurface required");
        SettingsValidation.Require(material.OpaqueSurfaceOnly, material.AssetPath, "opaqueSurfaceOnly required");
        SettingsValidation.Require(grain.All(v => v > 0), $"{material.AssetPath}.SpecularColor", "positive grain values required");
        SettingsValidation.Require(motion[1] > 0, $"{material.AssetPath}.AmbientColor", "positive motion speed required");
        SettingsValidation.Require(motion[3] <= 1, $"{material.AssetPath}.AmbientColor", "rim strength must be at most 1");
        SettingsValidation.Require(material.Parameters["DiffuseColor"][3] <= 1, $"{material.AssetPath}.DiffuseColor", "alpha must be at most 1");
        SettingsValidation.Require(material.BlendMode != MaterialBlendMode.Opaque, material.AssetPath, "focus material must not be Opaque");

        foreach (string name in new[] {

            "CustomFloat1",
            "CustomFloat2",
            "CustomFloat3"

        }

        ) {

            SettingsValidation.Require(material.Parameters.TryGetValue(name, out float[]? values) && values.Length == 1 && float.IsFinite(values[0]) && values[0] >= 0 && values[0] <= 1, $"{material.AssetPath}.{name}", "finite value in [0,1] required");

        }

        foreach (string name in new[] {

            "Shininess",
            "ShadowThreshold",
            "ShadowSmoothness",
            "SpecularStrength"

        }

        ) {

            SettingsValidation.Require(material.Parameters.TryGetValue(name, out float[]? values) && values.Length == 1 && float.IsFinite(values[0]) && values[0] >= 0 && (name == "ShadowThreshold" || values[0] <= 1), $"{material.AssetPath}.{name}", "finite coefficient in range required");

        }

    }

}
