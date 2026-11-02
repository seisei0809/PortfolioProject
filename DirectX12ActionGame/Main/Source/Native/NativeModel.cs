using System.Numerics;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Native;

/// <summary>
/// ModelHandleを所有し、Transform、Material、Animation、Morph、Enabled操作をC ABIへ渡す。
/// </summary>
internal unsafe sealed class NativeModel : IDisposable {

    /// <summary>
    /// 所有するModelのNative Handleを保持する。
    /// </summary>
    private void* _handle;

    /// <summary>
    /// 解放済みでないModelのHandleを取得する。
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

            NativeMethods.Model_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeModelを初期化する。
    /// </summary>
    /// <param name = "handle">Native Resourceを識別するハンドル</param>
    internal NativeModel(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("モデルのハンドルにはnullを指定できません。", nameof(handle));

    }
    /// <summary>
    /// 同じModelの表示PoseをこのInstanceへ複写して固定する。
    /// </summary>
    /// <param name = "source">命中情報または描画Poseの取得元</param>
    internal void CopyPoseFrom(NativeModel source) {

        ArgumentValidation.NotNull(source);
        CoreException.ThrowIfFailed(NativeMethods.Model_CopyPoseFrom(Handle, source.Handle));

    }
    /// <summary>
    /// 全Material Slotを共有Resourceで上書きする。
    /// </summary>
    /// <param name = "material">描画に適用するMaterial</param>
    internal void SetMaterialForAllSlots(NativeMaterial? material) => CoreException.ThrowIfFailed(NativeMethods.Model_SetMaterialForAllSlots(Handle,
        material is null ? null : material.DangerousHandle));
    /// <summary>
    /// このInstanceだけ指定Slotを非表示にする。
    /// </summary>
    /// <param name = "slots">非表示にする元Slot名</param>
    internal void SetHiddenSourceSlots(IReadOnlyList<string> slots) {

        using NativeUtf8String names = new(Seisei3DActionGame.Data.DataSerializer.Serialize(slots));
        CoreException.ThrowIfFailed(NativeMethods.Model_SetHiddenSourceSlots(Handle, names.Pointer));

    }
    /// <summary>
    /// 非Instanced Modelの描画層を変更する。
    /// </summary>
    /// <param name = "renderLayer">描画順と描画段階を選ぶLayer</param>
    internal void SetRenderLayer(Rendering.ModelRenderLayer renderLayer) {

        CoreException.ThrowIfFailed(NativeMethods.Model_SetRenderLayer(Handle, (CoreRenderLayer)renderLayer));

    }
    /// <summary>
    /// Instanceだけの色・Alpha・合成方法を上書きする。
    /// </summary>
    /// <param name = "tint">描画時に掛ける色倍率</param>
    /// <param name = "blendMode">描画色の合成方法</param>
    internal void SetTintOverride(Vector4 tint, Rendering.MaterialBlendMode blendMode) {

        CoreException.ThrowIfFailed(NativeMethods.Model_SetTintOverride(Handle, tint.X, tint.Y, tint.Z, tint.W, (CoreBlendMode)blendMode));

    }
    /// <summary>
    /// Transformを設定する。
    /// </summary>
    /// <param name = "transform">位置・回転・Scaleを持つScene Transform</param>
    internal void SetTransform(Transform transform) {

        CoreTransformData nativeTransform = ToCoreTransformData(transform);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetTransform(Handle, &nativeTransform));

    }
    /// <summary>
    /// Materialを設定する。
    /// </summary>
    /// <param name = "materialSlot">差し替えるModelのMaterial Slot</param>
    /// <param name = "material">描画に適用するMaterial</param>
    internal void SetMaterial(int materialSlot, NativeMaterial material) {

        ArgumentValidation.Nonnegative(materialSlot);
        ArgumentValidation.NotNull(material);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetMaterial(Handle, checked((uint)materialSlot), material.DangerousHandle));

    }
    /// <summary>
    /// 指定Material SlotをModel Asset既定Materialへ戻す。
    /// </summary>
    /// <param name = "materialSlot">差し替えるModelのMaterial Slot</param>
    internal void ResetMaterial(int materialSlot) {

        ArgumentValidation.Nonnegative(materialSlot);
        CoreException.ThrowIfFailed(NativeMethods.Model_ResetMaterial(Handle, checked((uint)materialSlot)));

    }
    /// <summary>
    /// false中はAnimation/Morph状態を保持したまま描画対象から除外する。
    /// </summary>
    /// <param name = "enabled">Native Resourceを有効にするか</param>
    internal void SetEnabled(bool enabled) => CoreException.ThrowIfFailed(NativeMethods.Model_SetEnabled(Handle, enabled ? 1 : 0));
    /// <summary>
    /// このModelが投影デカールを受けるかを設定する。
    /// </summary>
    /// <param name="receivesDecals">投影を受けるか</param>
    internal void SetReceivesDecals(bool receivesDecals) => CoreException.ThrowIfFailed(NativeMethods.Model_SetReceivesDecals(Handle,
        receivesDecals ? 1 : 0));
    /// <summary>
    /// Animationを設定する。
    /// </summary>
    /// <param name = "clipName">Model内のAnimation Take名</param>
    /// <param name = "restart">同じClipでも先頭から再開するか</param>
    internal void SetAnimation(string clipName, bool restart) {

        ArgumentException.ThrowIfNullOrWhiteSpace(clipName);
        using NativeUtf8String nativeClipName = new(clipName);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimation(Handle, nativeClipName.Pointer, restart ? 1 : 0));

    }
    /// <summary>
    /// Animation Playbackを設定する。
    /// </summary>
    /// <param name = "loop">Clipを繰り返し再生するか</param>
    /// <param name = "speed">Clipの基準速度に掛ける再生倍率</param>
    internal void SetAnimationPlayback(bool loop, float speed) {

        if (!float.IsFinite(speed) || speed < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(speed), "指定された値が許容範囲外です。");

        }

        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimationPlayback(Handle, loop ? 1 : 0, speed));

    }
    /// <summary>
    /// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
    /// </summary>
    /// <param name="seconds">0以上の有限秒</param>
    internal void SetAnimationTime(float seconds) {

        if (!float.IsFinite(seconds) || seconds < 0) {

            throw new ArgumentOutOfRangeException(nameof(seconds), "指定された値が許容範囲外です。");

        }
        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimationTime(Handle, seconds));

    }
    /// <summary>
    /// Nativeの再生中Clipの時刻と尺を取得する。
    /// </summary>
    /// <returns>Clip内の秒と全長</returns>
    internal AnimationClock GetAnimationClock() {

        CoreAnimationClock clock;
        CoreException.ThrowIfFailed(NativeMethods.Model_GetAnimationClock(Handle, &clock));
        return new AnimationClock(clock.timeSeconds, clock.durationSeconds);

    }
    /// <summary>
    /// Animation Finishedかどうかを確認する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsAnimationFinished() {

        int finished = 0;
        CoreException.ThrowIfFailed(NativeMethods.Model_IsAnimationFinished(Handle, &finished));
        return finished != 0;

    }
    /// <summary>
    /// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
    /// </summary>
    /// <param name = "nodeName">Model内のNodeを参照する名前</param>
    /// <param name = "position">World空間の発生位置</param>
    /// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
    internal bool TryGetNodePosition(string nodeName, out Vector3 position) {

        ArgumentException.ThrowIfNullOrWhiteSpace(nodeName);
        using NativeUtf8String nativeNodeName = new(nodeName);
        float* values = stackalloc float[3];
        int found = 0;
        CoreException.ThrowIfFailed(NativeMethods.Model_TryGetNodePosition(Handle, nativeNodeName.Pointer, values, &found));
        position = new Vector3(values[0], values[1], values[2]);
        return found != 0;

    }
    /// <summary>
    /// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
    /// </summary>
    /// <param name = "nodeName">Model内のNodeを参照する名前</param>
    /// <param name = "rotation">発射時に固定するWorld回転</param>
    /// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
    internal bool SetNodeRotationOffset(string nodeName, Quaternion rotation) {

        ArgumentException.ThrowIfNullOrWhiteSpace(nodeName);
        using NativeUtf8String nativeNodeName = new(nodeName);
        int found = 0;
        CoreException.ThrowIfFailed(NativeMethods.Model_SetNodeRotationOffset(Handle, nativeNodeName.Pointer,
            rotation.X, rotation.Y, rotation.Z, rotation.W, &found));
        return found != 0;

    }
    /// <summary>
    /// Animationの上から重ねた回転Offsetをすべて外す。
    /// </summary>
    internal void ClearNodeRotationOffsets() => CoreException.ThrowIfFailed(NativeMethods.Model_ClearNodeRotationOffsets(Handle));
    /// <summary>
    /// 次のClip切り替えから使うCrossfadeの秒数を設定する。
    /// </summary>
    /// <param name = "seconds">継続する時間の秒数</param>
    internal void SetAnimationCrossfade(float seconds) {

        if (!float.IsFinite(seconds) || seconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(seconds), "指定された値が許容範囲外です。");

        }

        CoreException.ThrowIfFailed(NativeMethods.Model_SetAnimationCrossfade(Handle, seconds));

    }
    /// <summary>
    /// Morphを設定する。
    /// </summary>
    /// <param name = "targetName">Morph Targetを参照する名前</param>
    /// <param name = "weight">Morph Targetに適用するWeight</param>
    internal void SetMorph(string targetName, float weight) {

        ArgumentException.ThrowIfNullOrWhiteSpace(targetName);
        if (!float.IsFinite(weight)) {

            throw new ArgumentOutOfRangeException(nameof(weight), "指定された値が許容範囲外です。");

        }

        using NativeUtf8String nativeTargetName = new(targetName);
        CoreException.ThrowIfFailed(NativeMethods.Model_SetMorph(Handle, nativeTargetName.Pointer, weight));

    }
    /// <summary>
    /// Morphsをクリアする。
    /// </summary>
    internal void ClearMorphs() => CoreException.ThrowIfFailed(NativeMethods.Model_ClearMorphs(Handle));
    /// <summary>
    /// Native Transform形式へ値を変換する。
    /// </summary>
    /// <param name = "transform">位置・回転・Scaleを持つScene Transform</param>
    /// <returns>Native境界へ渡す位置・回転・ScaleのSnapshot</returns>
    internal static CoreTransformData ToCoreTransformData(Transform transform) {

        transform.Validate();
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
    /// 名前と独立Weightを一括で渡す。
    /// </summary>
    /// <param name = "weights">Morph名と適用Weightの対応表</param>
    internal void SetMorphWeights(IReadOnlyDictionary<string, float> weights) {

        ArgumentValidation.NotNull(weights);
        if (weights.Count > 8) {

            throw new ArgumentException("モーフの対象数は8個以下にしてください。", nameof(weights));

        }

        CoreMorphWeightData* data = stackalloc CoreMorphWeightData[weights.Count];
        IntPtr[] names = new IntPtr[weights.Count];
        int index = 0;
        try {

            foreach ((string name, float weight) in weights) {

                ArgumentException.ThrowIfNullOrWhiteSpace(name);
                if (!float.IsFinite(weight) || weight < 0 || weight > 1) {

                    throw new ArgumentOutOfRangeException(nameof(weights), "指定された値が許容範囲外です。");

                }

                names[index] = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8(name);
                data[index].targetNameUtf8 = (sbyte*)names[index];
                data[index].weight = weight;
                ++index;

            }

            CoreException.ThrowIfFailed(NativeMethods.Model_SetMorphWeights(Handle, data, (uint)weights.Count));

        }
        finally {

            foreach (IntPtr name in names) {

                System.Runtime.InteropServices.Marshal.FreeCoTaskMem(name);

            }

        }

    }
    /// <summary>
    /// 実際にImportされたMorph名を取得する。
    /// </summary>
    /// <returns>Morph名の一覧</returns>
    internal string[] GetMorphNames() {

        uint required = 0;
        CoreException.ThrowIfFailed(NativeMethods.Model_GetMorphNames(Handle, null, 0, &required));
        byte[] bytes = new byte[required];
        fixed (byte* buffer = bytes) {

            CoreException.ThrowIfFailed(NativeMethods.Model_GetMorphNames(Handle, (sbyte*)buffer, required, &required));

        }

        return System.Text.Encoding.UTF8.GetString(bytes, 0, (int)required - 1).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    }

}
