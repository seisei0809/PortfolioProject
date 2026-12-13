namespace Seisei3DActionGame.Native;

/// <summary>
/// SpriteHandleを所有し、Screen Sprite描画DataをC ABIへ同期する。
/// </summary>
internal unsafe sealed class NativeSprite : IDisposable {

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.Sprite_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeSpriteを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeSprite(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("Spriteのハンドルにはnullを指定できません。", nameof(handle));

    }
    /// <summary>
    /// 描く値をまとめて差し替える。
    /// </summary>
    /// <param name="data">新しい位置・大きさ・色</param>
    internal void SetData(CoreSpriteData data) => CoreException.ThrowIfFailed(NativeMethods.Sprite_SetData(Handle, &data));
    /// <summary>
    /// 描くピクセルシェーダーを差し替える。空文字なら標準へ戻す。
    /// </summary>
    /// <param name="path">シェーダーのAsset Path</param>
    internal void SetShader(string path) {

        using NativeUtf8String nativePath = new(path);
        CoreException.ThrowIfFailed(NativeMethods.Sprite_SetShader(Handle, nativePath.Pointer));

    }
    /// <summary>
    /// 差し替えたシェーダーへ渡す値を設定する。
    /// </summary>
    /// <param name="values">並べた値</param>
    internal void SetShaderParameters(ReadOnlySpan<System.Numerics.Vector4> values) {

        fixed (System.Numerics.Vector4* pointer = values) {

            CoreException.ThrowIfFailed(NativeMethods.Sprite_SetShaderParameters(Handle, (float*)pointer, (uint)values.Length));

        }

    }

    /// <summary>
    /// Coreが返したHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;

    /// <summary>
    /// 破棄していないかを確かめてHandleを取得する。
    /// </summary>
    private void* Handle {

        get {

            ArgumentValidation.NotDisposed(_handle == null, this);
            return _handle;

        }

    }

}
