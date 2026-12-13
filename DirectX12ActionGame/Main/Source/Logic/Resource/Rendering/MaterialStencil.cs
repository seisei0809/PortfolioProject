using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ステンシルの値を比べる方法を定義する。値はCoreの比較の番号と同じ。
/// </summary>
public enum StencilCompare {

    Never = 1,
    Less = 2,
    Equal = 3,
    LessEqual = 4,
    Greater = 5,
    NotEqual = 6,
    GreaterEqual = 7,
    Always = 8

}

/// <summary>
/// ステンシルの値の書き換え方を定義する。値はCoreの操作の番号と同じ。
/// </summary>
public enum StencilOperation {

    Keep = 1,
    Zero = 2,
    Replace = 3,
    IncrementClamp = 4,
    DecrementClamp = 5,
    Invert = 6,
    IncrementWrap = 7,
    DecrementWrap = 8

}

/// <summary>
/// Materialで描く時のステンシルの比較と書き込み。描画先が深度（とステンシル）を持つ時に効く。
/// 例：人物をReplaceで1を書き、別のMaterialをEqualで1の所だけに描く。
/// </summary>
/// <param name="Reference">比べる値と、Replaceで書く値（0〜255）</param>
/// <param name="Compare">描画先の値との比べ方</param>
/// <param name="Pass">比較と深度テストに通った時の書き換え</param>
/// <param name="Fail">比較に落ちた時の書き換え</param>
/// <param name="DepthFail">比較に通り深度テストに落ちた時の書き換え</param>
/// <param name="ReadMask">比べる時に使うビット</param>
/// <param name="WriteMask">書き換えるビット</param>
public readonly record struct MaterialStencil(byte Reference, StencilCompare Compare = StencilCompare.Always,
    StencilOperation Pass = StencilOperation.Keep, StencilOperation Fail = StencilOperation.Keep,
    StencilOperation DepthFail = StencilOperation.Keep, byte ReadMask = 0xFF, byte WriteMask = 0xFF) {

    /// <summary>
    /// Coreへ渡す値へ変換する。
    /// </summary>
    /// <returns>Coreへ渡す値</returns>
    internal CoreStencilData ToNative() => new() {

        enabled = 1,
        reference = Reference,
        readMask = ReadMask,
        writeMask = WriteMask,
        compare = (CoreCompareFunction)Compare,
        pass = (CoreStencilOperation)Pass,
        fail = (CoreStencilOperation)Fail,
        depthFail = (CoreStencilOperation)DepthFail

    };

}

/// <summary>
/// Modelの頂点の種類を定義する。Materialの頂点シェーダーは種類ごとに差し替える。
/// </summary>
public enum ModelVertexKind {

    Static = 0,
    Skinned = 1,
    Instanced = 2,
    SkinnedInstanced = 3

}
