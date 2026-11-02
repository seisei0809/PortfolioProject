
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

            SettingsValidation.Require(material.Parameters.TryGetValue(name,
                out float[]? values) && values.Length == 4 && values.All(v => float.IsFinite(v) && v >= 0),
                $"{material.AssetPath}.{name}", "色の四要素には0以上の有限値を指定してください。");

        }

        float[] grain = material.Parameters["SpecularColor"];
        float[] motion = material.Parameters["AmbientColor"];
        SettingsValidation.Require(material.InheritSurface, material.AssetPath, "inheritSurfaceを指定してください。");
        SettingsValidation.Require(material.OpaqueSurfaceOnly, material.AssetPath, "opaqueSurfaceOnlyを指定してください。");
        SettingsValidation.Require(grain.All(v => v > 0), $"{material.AssetPath}.SpecularColor", "粒状表現の値には正の値を指定してください。");
        SettingsValidation.Require(motion[1] > 0, $"{material.AssetPath}.AmbientColor", "移動速度には正の値を指定してください。");
        SettingsValidation.Require(motion[3] <= 1, $"{material.AssetPath}.AmbientColor", "輪郭の強さは1以下にしてください。");
        SettingsValidation.Require(material.Parameters["DiffuseColor"][3] <= 1, $"{material.AssetPath}.DiffuseColor",
            "アルファ値は1以下にしてください。");
        SettingsValidation.Require(material.BlendMode != MaterialBlendMode.Opaque, material.AssetPath, "注目演出のマテリアルにOpaqueは使えません。");

        foreach (string name in new[] {

            "CustomFloat1",
            "CustomFloat2",
            "CustomFloat3"

        }

        ) {

            SettingsValidation.Require(material.Parameters.TryGetValue(name,
                out float[]? values) && values.Length == 1 && float.IsFinite(values[0]) && values[0] >= 0 && values[0] <= 1,
                $"{material.AssetPath}.{name}", "0以上1以下の有限値を指定してください。");

        }

        foreach (string name in new[] {

            "Shininess",
            "ShadowThreshold",
            "ShadowSmoothness",
            "SpecularStrength"

        }

        ) {

            SettingsValidation.Require(material.Parameters.TryGetValue(name,
                out float[]? values) && values.Length == 1 && float.IsFinite(values[0]) && values[0] >= 0 && (name == "ShadowThreshold" || values[0] <= 1),
                $"{material.AssetPath}.{name}", "指定範囲内の有限な係数を指定してください。");

        }

    }

}
