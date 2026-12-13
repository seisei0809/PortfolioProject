using Seisei3DActionGame.Framework;
using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// CorePhysicsBodyHandleを所有し、Transform、設定、Velocity、Trigger操作をC ABIへ渡す。
/// </summary>
internal unsafe sealed class NativePhysicsBody : IDisposable {

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.PhysicsBody_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativePhysicsBodyを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativePhysicsBody(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("PhysicsBodyのハンドルにはnullを指定できません。", nameof(handle));

    }

    /// <summary>
    /// Dangerous Handleを取得する。
    /// </summary>
    internal void* DangerousHandle => Handle;

    /// <summary>
    /// 物体の位置と向きを直接設定する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    internal void SetTransform(Transform transform) {

        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetTransform(Handle, &nativeTransform));

    }
    /// <summary>
    /// Size、摩擦、Trigger、Collision Filter等のRuntime設定をNativeへ反映する。
    /// BodyTypeとShapeTypeは生成後に変更できない。
    /// </summary>
    internal void SetData(CorePhysicsBodyData data) => CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetData(Handle, &data));
    /// <summary>
    /// Actorを維持したまま形状の全寸法を変える。
    /// </summary>
    /// <param name="size">正の有限な全寸法</param>
    internal void SetSize(Vector3 size) => CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetSize(Handle, size.X, size.Y, size.Z));
    /// <summary>
    /// 以前の中心から現在位置へのPhysX Sweepを調べる。
    /// </summary>
    /// <param name="other">対象のBody</param>
    /// <param name="previous">以前の中心</param>
    /// <param name="fraction">最初の接触割合</param>
    /// <returns>接触したか</returns>
    internal bool Sweep(NativePhysicsBody other, Vector3 previous, out float fraction) {

        float nativeFraction = 1.0f;
        int hit = 0;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_Sweep(Handle, other.Handle, previous.X, previous.Y,
            previous.Z, &nativeFraction, &hit));
        fraction = nativeFraction;
        return hit != 0;

    }
    /// <summary>
    /// false中はPhysX Simulation、Trigger判定、Debug Drawへの参加を停止する。
    /// </summary>
    internal void SetEnabled(bool enabled) => CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetEnabled(Handle, enabled ? 1 : 0));
    /// <summary>
    /// Kinematic Targetを設定する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    internal void SetKinematicTarget(Transform transform) {

        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetKinematicTarget(Handle, &nativeTransform));

    }
    /// <summary>
    /// Dynamicを初期状態または指定状態へ戻す。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    internal void ResetDynamic(Transform transform) {

        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_ResetDynamic(Handle, &nativeTransform));

    }
    /// <summary>
    /// Linear Velocityを設定する。
    /// </summary>
    /// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
    internal void SetLinearVelocity(Vector3 velocity) {

        if (!float.IsFinite(velocity.X) || !float.IsFinite(velocity.Y) || !float.IsFinite(velocity.Z)) {

            throw new ArgumentOutOfRangeException(nameof(velocity), "指定された値が許容範囲外です。");

        }

        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_SetLinearVelocity(Handle, velocity.X, velocity.Y, velocity.Z));

    }
    /// <summary>
    /// Linear Velocityを取得する。
    /// </summary>
    /// <returns>今の速度（m/秒）</returns>
    internal Vector3 GetLinearVelocity() {

        float x = 0.0f;
        float y = 0.0f;
        float z = 0.0f;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_GetLinearVelocity(Handle, &x, &y, &z));
        return new Vector3(x, y, z);

    }
    /// <summary>
    /// Impulseを追加する。
    /// </summary>
    /// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
    internal void AddImpulse(Vector3 impulse) {

        if (!float.IsFinite(impulse.X) || !float.IsFinite(impulse.Y) || !float.IsFinite(impulse.Z)) {

            throw new ArgumentOutOfRangeException(nameof(impulse), "指定された値が許容範囲外です。");

        }

        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_AddImpulse(Handle, impulse.X, impulse.Y, impulse.Z));

    }
    /// <summary>
    /// Transform Toを指定された出力先へ複製する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    internal void CopyTransformTo(Transform transform) {

        ArgumentValidation.NotNull(transform);
        CoreTransformData native = default;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_GetTransform(Handle, &native));
        transform.Position[0] = native.position[0];
        transform.Position[1] = native.position[1];
        transform.Position[2] = native.position[2];
        transform.Rotation[0] = native.rotation[0];
        transform.Rotation[1] = native.rotation[1];
        transform.Rotation[2] = native.rotation[2];
        transform.Scale[0] = native.scale[0];
        transform.Scale[1] = native.scale[1];
        transform.Scale[2] = native.scale[2];

    }
    /// <summary>
    /// Trigger Overlappingかどうかを確認する。
    /// </summary>
    /// <param name="other">重なりを判定する相手Physics Body</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsTriggerOverlapping(NativePhysicsBody other) {

        ArgumentValidation.NotNull(other);
        int overlapping = 0;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_IsTriggerOverlapping(Handle, other.DangerousHandle, &overlapping));
        return overlapping != 0;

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
