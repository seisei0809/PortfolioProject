using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Native;

/// <summary>
/// ModelHandleを所有し、Transform、Material、Animation、Morph、Enabled操作をC ABIへ渡す。
/// </summary>
internal unsafe sealed class NativeModel : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Model_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeModelを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeModel(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Model handle must not be null.", nameof(handle));
    }
    /// <summary>
    /// Transformを設定する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    internal void SetTransform(Transform transform)
    {
        /// <summary>
        /// nativeTransformを保持する。
        /// </summary>
        CoreTransformData nativeTransform = ToCoreTransformData(transform);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetTransform(Handle, &nativeTransform));
    }
    /// <summary>
    /// Materialを設定する。
    /// </summary>
    /// <param name="materialSlot">対象要素のIndex</param>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    internal void SetMaterial(int materialSlot, NativeMaterial material)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialSlot);
        ArgumentNullException.ThrowIfNull(material);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetMaterial(
            Handle,
            checked((uint)materialSlot),
            material.DangerousHandle));
    }
    /// <summary>
    /// 指定Material SlotをModel Asset既定Materialへ戻す。
    /// </summary>
    internal void ResetMaterial(int materialSlot)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(materialSlot);
        CoreException.ThrowIfFailed(NativeMethods.Model_ResetMaterial(
            Handle,
            checked((uint)materialSlot)));
    }
    /// <summary>
    /// false中はAnimation/Morph状態を保持したまま描画対象から除外する。
    /// </summary>
    internal void SetEnabled(bool enabled) =>
        CoreException.ThrowIfFailed(NativeMethods.Model_SetEnabled(Handle, enabled ? 1 : 0));
    /// <summary>
    /// Animationを設定する。
    /// </summary>
    /// <param name="clipName">再生するAnimation Clip名</param>
    /// <param name="restart">先頭から再開する場合はtrue</param>
    internal void SetAnimation(string clipName, bool restart)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clipName);
        /// <summary>
        /// nativeClipNameを保持する。
        /// </summary>
        using NativeUtf8String nativeClipName = new(clipName);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimation(
            Handle,
            nativeClipName.Pointer,
            restart ? 1 : 0));
    }
    /// <summary>
    /// Animation Playbackを設定する。
    /// </summary>
    /// <param name="loop">Loop再生する場合はtrue</param>
    /// <param name="speed">Animation再生倍率</param>
    internal void SetAnimationPlayback(bool loop, float speed)
    {
        if (!float.IsFinite(speed) || speed < 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(speed));
        }
        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimationPlayback(
            Handle,
            loop ? 1 : 0,
            speed));
    }
    /// <summary>
    /// Animation Finishedかどうかを確認する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsAnimationFinished()
    {
        /// <summary>
        /// finishedを保持する。
        /// </summary>
        int finished = 0;
        CoreException.ThrowIfFailed(NativeMethods.Model_IsAnimationFinished(Handle, &finished));
        return finished != 0;
    }
    /// <summary>
    /// Morphを設定する。
    /// </summary>
    /// <param name="targetName">AnimationまたはMorphの対象名</param>
    /// <param name="weight">Morph Targetへ適用するWeight</param>
    internal void SetMorph(string targetName, float weight)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetName);
        if (!float.IsFinite(weight))
        {
            throw new ArgumentOutOfRangeException(nameof(weight));
        }
        /// <summary>
        /// nativeTargetNameを保持する。
        /// </summary>
        using NativeUtf8String nativeTargetName = new(targetName);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetMorph(Handle, nativeTargetName.Pointer, weight));
    }
    /// <summary>
    /// Morphsをクリアする。
    /// </summary>
    internal void ClearMorphs() =>
        CoreException.ThrowIfFailed(NativeMethods.Model_ClearMorphs(Handle));
    /// <summary>
    /// Native Transform形式へ値を変換する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    /// <returns>変換後の値を返す。</returns>
    internal static CoreTransformData ToCoreTransformData(Transform transform)
    {
        transform.Validate();
        /// <summary>
        /// nativeを保持する。
        /// </summary>
        CoreTransformData native = default;
        native.position[0] = transform.Position[0];
        native.position[1] = transform.Position[1];
        native.position[2] = transform.Position[2];
        native.rotation[0] = transform.Rotation[0];
        native.rotation[1] = transform.Rotation[1];
        native.rotation[2] = transform.Rotation[2];
        native.scale[0] = transform.Scale[0];
        native.scale[1] = transform.Scale[1];
        native.scale[2] = transform.Scale[2];
        return native;
    }

    /// <summary>
    /// handleを保持する。
    /// </summary>
    private void* _handle;
    /// <summary>
    /// Handleを取得する。
    /// </summary>
    private void* Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_handle == null, this);
            return _handle;
        }
    }
}
