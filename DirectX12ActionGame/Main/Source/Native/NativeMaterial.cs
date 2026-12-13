using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// MaterialHandleを所有し、Shader・Texture・Parameter変更をC ABIへ渡す。
/// </summary>
internal unsafe sealed class NativeMaterial : IDisposable {

    /// <summary>
    /// Coreが返したHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;

    /// <summary>
    /// Dangerous Handleを取得する。
    /// </summary>
    internal void* DangerousHandle => Handle;

    /// <summary>
    /// 破棄していないかを確かめてHandleを取得する。
    /// </summary>
    private void* Handle {

        get {

            ArgumentValidation.NotDisposed(_handle == null, this);
            return _handle;

        }

    }

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.Material_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeMaterialを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeMaterial(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("マテリアルのハンドルにはnullを指定できません。", nameof(handle));

    }
    /// <summary>
    /// Builtin Shaderを設定する。
    /// </summary>
    /// <param name="name">Custom Shader登録を識別する名前</param>
    internal void SetBuiltinShader(string name) {

        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetBuiltinShader(Handle, nativeName.Pointer));

    }
    /// <summary>
    /// Custom Shaderを設定する。
    /// </summary>
    /// <param name="compiledAssetPath">compiledAssetのLogical PathまたはFile Path</param>
    internal void SetCustomShader(string compiledAssetPath) {

        using NativeUtf8String nativePath = new(compiledAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetCustomShader(Handle, nativePath.Pointer));

    }
    /// <summary>
    /// 影を描く時に使うCustom Pixel Shaderを設定する。
    /// </summary>
    /// <param name="compiledAssetPath">影用compiledAssetのLogical Path</param>
    internal void SetCustomShadowShader(string compiledAssetPath) {

        using NativeUtf8String nativePath = new(compiledAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetCustomShadowShader(Handle, nativePath.Pointer));

    }
    /// <summary>
    /// 頂点の種類ごとの頂点シェーダーを差し替える。空文字で標準へ戻す。
    /// </summary>
    /// <param name="kind">頂点の種類</param>
    /// <param name="compiledAssetPath">頂点シェーダー（.cso）のLogical Path</param>
    internal void SetVertexShader(CoreVertexKind kind, string compiledAssetPath) {

        using NativeUtf8String nativePath = new(compiledAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetVertexShader(Handle, kind, nativePath.Pointer));

    }
    /// <summary>
    /// ステンシルの比較と書き込みを設定する。
    /// </summary>
    /// <param name="stencil">ステンシルの設定</param>
    internal void SetStencil(CoreStencilData stencil) => CoreException.ThrowIfFailed(NativeMethods.Material_SetStencil(Handle, &stencil));
    /// <summary>
    /// Shaderへ渡す数値を名前で設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="value">Material float Parameterへ設定する値</param>
    internal void SetFloat(string name, float value) {

        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetFloat(Handle, nativeName.Pointer, value));

    }
    /// <summary>
    /// Shaderへ渡す4成分の値を名前で設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="vector">Materialに渡す4成分の値</param>
    internal void SetVector4(string name, Vector4 vector) {

        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetVector4(Handle, nativeName.Pointer, vector.X, vector.Y, vector.Z, vector.W));

    }
    /// <summary>
    /// 名前の付いたTexture枠へ画像を設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal void SetTexture(string name, string logicalPath) {

        using NativeUtf8String nativeName = new(name);
        using NativeUtf8String nativePath = new(logicalPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetTexture(Handle, nativeName.Pointer, nativePath.Pointer));

    }
    /// <summary>
    /// Texture枠へゲーム側の描画先を割り当てる。
    /// </summary>
    /// <param name="name">Texture枠の名前</param>
    /// <param name="renderTexture">読む描画先</param>
    internal void SetRenderTexture(string name, RenderTexture renderTexture) {

        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetRenderTexture(Handle, nativeName.Pointer,
            renderTexture.DangerousHandle));

    }
    /// <summary>
    /// このMaterialを使う面を描くかを設定する。
    /// </summary>
    /// <param name="visible">描画対象にする場合はtrue</param>
    internal void SetVisible(bool visible) => CoreException.ThrowIfFailed(NativeMethods.Material_SetVisible(Handle, visible ? 1 : 0));
    /// <summary>
    /// Blend Modeを設定する。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
    internal void SetBlendMode(CoreBlendMode blendMode) => CoreException.ThrowIfFailed(NativeMethods.Material_SetBlendMode(Handle,
        blendMode));
    /// <summary>
    /// 元Slotの質感をどこまで引き継ぐかを設定する。
    /// </summary>
    /// <param name="inheritance">引き継ぐ範囲</param>
    internal void SetSurfaceInheritance(CoreSurfaceInheritance inheritance) => CoreException.ThrowIfFailed(
        NativeMethods.Material_SetSurfaceInheritance(Handle, inheritance));
    /// <summary>
    /// 読むレイヤーの深度（段の番号のビットの組、段0がt7）を描画側へ渡す。読むMaterialで描くModelがあるFrameはその段の深度を写す。
    /// </summary>
    /// <param name="stages">読む段の番号のビットの組</param>
    internal void SetLayerDepthReads(uint stages) => CoreException.ThrowIfFailed(NativeMethods.Material_SetLayerDepthReads(Handle, stages));
    /// <summary>
    /// 深度テストをするかを描画側へ渡す。独自PixelShaderのMaterialだけに効く。
    /// </summary>
    /// <param name="enabled">深度テストをするならtrue</param>
    internal void SetDepthTest(bool enabled) => CoreException.ThrowIfFailed(NativeMethods.Material_SetDepthTest(Handle, enabled ? 1 : 0));
    /// <summary>
    /// 元Slotの合成と除外名を描画側へ渡す。
    /// </summary>
    /// <param name="opaqueOnly">Opaqueだけを対象にするか</param>
    /// <param name="excludedSlots">演出を重ねないSlot名</param>
    internal void SetSurfaceSelection(bool opaqueOnly, IReadOnlyList<string> excludedSlots) {

        using NativeUtf8String names = new(Seisei3DActionGame.Data.DataSerializer.Serialize(excludedSlots));
        CoreException.ThrowIfFailed(NativeMethods.Material_SetSurfaceSelection(Handle, opaqueOnly ? 1 : 0, names.Pointer));

    }
    /// <summary>
    /// 指定する描画用途のPSOを事前に用意する。
    /// </summary>
    /// <param name="useSkinning">Skinningを使用するか</param>
    /// <param name="fullscreen">画面全体を描くか</param>
    internal void Prepare(bool useSkinning,
        bool fullscreen) => CoreException.ThrowIfFailed(NativeMethods.Material_Prepare(Handle, useSkinning ? 1 : 0,
        fullscreen ? CoreMaterialUsage.CoreMaterialUsage_Fullscreen : CoreMaterialUsage.CoreMaterialUsage_Model));
    /// <summary>
    /// 画像またはCustom PixelShaderの投影用PSOを準備する。
    /// </summary>
    internal void PrepareDecal() => CoreException.ThrowIfFailed(NativeMethods.Material_Prepare(Handle, 0,
        CoreMaterialUsage.CoreMaterialUsage_Decal));
    /// <summary>
    /// 体の外側に縁を描くPSOを準備する。
    /// </summary>
    internal void PrepareModelScreen() => CoreException.ThrowIfFailed(NativeMethods.Material_Prepare(Handle, 0,
        CoreMaterialUsage.CoreMaterialUsage_ModelScreen));

}
