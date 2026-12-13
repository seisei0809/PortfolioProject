namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreTextHandleを所有し、文字列とScreen Text描画DataをC ABIへ同期する。
/// </summary>
internal unsafe sealed class NativeText : IDisposable {

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.Text_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeTextを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeText(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("テキストのハンドルにはnullを指定できません。", nameof(handle));

    }
    /// <summary>
    /// 表示する文字列を差し替える。
    /// </summary>
    /// <param name="text">設定または変換する文字列</param>
    internal void SetText(string text) {

        ArgumentValidation.NotNull(text);
        using NativeUtf8String nativeText = new(text);
        CoreException.ThrowIfFailed(NativeMethods.Text_SetText(Handle, nativeText.Pointer));

    }
    /// <summary>
    /// 描く値をまとめて差し替える。
    /// </summary>
    /// <param name="data">新しい位置・大きさ・色</param>
    internal void SetData(CoreTextData data) => CoreException.ThrowIfFailed(NativeMethods.Text_SetData(Handle, &data));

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
