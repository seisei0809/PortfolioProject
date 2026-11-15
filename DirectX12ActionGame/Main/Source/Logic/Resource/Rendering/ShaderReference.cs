namespace Seisei3DActionGame.Rendering;

/// <summary>
/// BuiltinShaderで使用する列挙値を定義する。
/// </summary>
public enum BuiltinShader {

    Phong,
    Sprite,
    Fullscreen,
    Decal

}

/// <summary>
/// BuiltinまたはCustom Shaderのどちらを使うかをMaterial JSON上で表す。
/// </summary>
public sealed class ShaderReference {

    /// <summary>
    /// Builtinを取得または設定する。
    /// </summary>
    public BuiltinShader? Builtin { get; set; }
    /// <summary>
    /// Pack内のCustom Shader Pathを取得または設定する。
    /// </summary>
    public string? Custom { get; set; }
    /// <summary>
    /// 影を描く時に使うPack内のCustom Pixel Shader Pathを取得または設定する。nullなら既定の影を使う。
    /// </summary>
    public string? Shadow { get; set; }
    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    public void Validate() {

        bool hasBuiltin = Builtin is not null;
        bool hasCustom = !string.IsNullOrWhiteSpace(Custom);
        if (hasBuiltin == hasCustom) {

            throw new InvalidDataException("Materialのシェーダーは組み込みか独自のどちらか一つを指定してください。");

        }

    }

}
