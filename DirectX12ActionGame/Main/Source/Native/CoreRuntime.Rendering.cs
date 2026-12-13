using System.Text;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Native;

public unsafe sealed partial class CoreRuntime {

    /// <summary>
    /// 1Frameの描画の手順を組み立てる描画パイプラインを設定する。以後のEndFrameで、このパイプラインが並べた順に描く。
    /// </summary>
    /// <param name="pipeline">使う描画パイプライン</param>
    public void SetRenderPipeline(RenderPipeline pipeline) {

        _renderPipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));

    }
    /// <summary>
    /// 描画パイプラインのパスの並びをCoreへ渡して検証させる。
    /// </summary>
    /// <param name="passes">パスの並び</param>
    internal void SetRenderPasses(ReadOnlySpan<CoreRenderPassData> passes) {

        fixed (CoreRenderPassData* pointer = passes) {

            CoreException.ThrowIfFailed(NativeMethods.Core_SetRenderPasses(Handle, pointer, (uint)passes.Length));

        }

    }
    /// <summary>
    /// 位置・注視点・画角とClip範囲をNative Cameraへ同期する。
    /// </summary>
    /// <param name="position">World空間の発生位置</param>
    /// <param name="forward">World空間の正面単位方向</param>
    /// <param name="up">World空間の上方向</param>
    /// <param name="fovYDegrees">Cameraの縦方向画角の度数</param>
    /// <param name="nearZ">CameraのNear面までの距離</param>
    /// <param name="farZ">CameraのFar面までの距離</param>
    public void SetCamera(Vector3 position, Vector3 forward, Vector3 up, float fovYDegrees, float nearZ, float farZ) {

        CoreCameraData camera = default;
        camera.position[0] = position.X;
        camera.position[1] = position.Y;
        camera.position[2] = position.Z;
        camera.forward[0] = forward.X;
        camera.forward[1] = forward.Y;
        camera.forward[2] = forward.Z;
        camera.up[0] = up.X;
        camera.up[1] = up.Y;
        camera.up[2] = up.Z;
        camera.fovYDegrees = fovYDegrees;
        camera.nearZ = nearZ;
        camera.farZ = farZ;
        CoreException.ThrowIfFailed(NativeMethods.Core_SetCamera(Handle, &camera));

    }
    /// <summary>
    /// Render Settingsを設定する。
    /// </summary>
    /// <param name="settings">適用する設定Data</param>
    public void SetRenderSettings(RenderSettings settings) {

        ArgumentValidation.NotNull(settings);
        CoreRenderSettingsData nativeSettings = ToNativeRenderSettings(settings);
        CoreException.ThrowIfFailed(NativeMethods.Core_SetRenderSettings(Handle, &nativeSettings));

    }
    /// <summary>
    /// Skyboxと距離FogをCoreへ設定する。
    /// </summary>
    /// <param name="settings">ゲーム側で検証する環境設定</param>
    public void SetEnvironment(EnvironmentSettings settings) {

        ArgumentValidation.NotNull(settings);
        settings.Validate();
        byte[] path = Encoding.UTF8.GetBytes(settings.SkyboxTexture + "\0");
        fixed (byte* pathPointer = path) {

            CoreEnvironmentData data = default;
            data.skyboxTexturePathUtf8 = (sbyte*)pathPointer;
            data.skyboxYawDegrees = settings.SkyboxYawDegrees;
            data.skyboxExposure = settings.SkyboxExposure;
            data.fogEnabled = settings.FogEnabled ? 1 : 0;
            data.fogStart = settings.FogStart;
            data.fogEnd = settings.FogEnd;
            data.fogMaximumOpacity = settings.FogMaximumOpacity;
            data.directionalShadowStrength = settings.DirectionalShadowStrength;
            for (int index = 0; index < 3; ++index) {

                data.fogColor[index] = settings.FogColor[index];

            }
            CoreException.ThrowIfFailed(NativeMethods.Core_SetEnvironment(Handle, &data));

        }

    }
    /// <summary>
    /// 最大数を確認して表示順の末尾へ登録する。
    /// </summary>
    /// <param name="decal">Coreが描画状態を読む表示</param>
    internal void RegisterDecal(Decal decal) {

        ArgumentValidation.NotDisposed(_handle == null, this);
        if (_decals.Count >= 128) {

            throw new InvalidOperationException("登録できるデカールは128個までです。");

        }
        _decals.Add(decal);

    }
    /// <summary>
    /// 所有者が解除した表示を次Frameの一覧から外す。
    /// </summary>
    /// <param name="decal">解除対象</param>
    internal void UnregisterDecal(Decal decal) => _decals.Remove(decal);
    /// <summary>
    /// ゲーム側の描画先を作り、そのHandleを返す。
    /// </summary>
    /// <param name="desc">大きさと形式</param>
    /// <returns>描画先のHandle</returns>
    internal void* CreateRenderTexture(CoreRenderTextureDesc desc) {

        void* renderTextureHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.RenderTexture_Create(Handle, &desc, &renderTextureHandle));
        return renderTextureHandle;

    }
    /// <summary>
    /// DrawRenderersで場面以外から描くCameraの一覧をCoreへ渡す。番号1が先頭。
    /// </summary>
    /// <param name="cameras">Cameraの一覧</param>
    internal void SetRenderCameras(ReadOnlySpan<CoreCameraData> cameras) {

        fixed (CoreCameraData* pointer = cameras) {

            CoreException.ThrowIfFailed(NativeMethods.Core_SetRenderCameras(Handle, cameras.IsEmpty ? null : pointer, (uint)cameras.Length));

        }

    }
    /// <summary>
    /// 描画設定を、C APIへ渡す形へ変える。
    /// </summary>
    /// <param name="settings">適用する設定Data</param>
    /// <returns>Native境界へ渡す描画設定の値Snapshot</returns>
    internal static CoreRenderSettingsData ToNativeRenderSettings(RenderSettings settings) {

        ArgumentValidation.NotNull(settings);
        settings.Validate();
        CoreRenderSettingsData native = default;
        native.clearColor[0] = settings.ClearColor[0];
        native.clearColor[1] = settings.ClearColor[1];
        native.clearColor[2] = settings.ClearColor[2];
        native.clearColor[3] = settings.ClearColor[3];
        native.normalMappingEnabled = settings.NormalMappingEnabled ? 1 : 0;
        native.gpuInstancingEnabled = settings.GpuInstancingEnabled ? 1 : 0;
        native.bloomEnabled = settings.BloomEnabled ? 1 : 0;
        native.particleTrailEnabled = settings.ParticleTrailEnabled ? 1 : 0;
        native.debugUiEnabled = settings.DebugUiEnabled ? 1 : 0;
        native.physicsDebugDrawEnabled = settings.PhysicsDebugDrawEnabled ? 1 : 0;
        native.swayEnabled = settings.SwayEnabled ? 1 : 0;
        native.bloomThreshold = settings.BloomThreshold;
        native.bloomKnee = settings.BloomKnee;
        native.bloomStrength = settings.BloomStrength;
        native.bloomBlurScale = settings.BloomBlurScale;
        native.directionalShadowDistance = settings.DirectionalShadowDistance;
        native.directionalShadowSize = settings.DirectionalShadowSize;
        native.directionalShadowNearZ = settings.DirectionalShadowNearZ;
        native.directionalShadowFarZ = settings.DirectionalShadowFarZ;
        native.directionalShadowViewDistance = settings.DirectionalShadowViewDistance;
        native.directionalShadowNearSplit = settings.DirectionalShadowNearSplit;
        native.directionalShadowMiddleSplit = settings.DirectionalShadowMiddleSplit;
        native.directionalShadowBlendFraction = settings.DirectionalShadowBlendFraction;
        return native;

    }
    /// <summary>
    /// 全表示を1回のC ABI呼出しで複写し、前Frameの残りも確実に消す。
    /// </summary>
    private void SynchronizeDecals() {

        CoreDecalData* entries = stackalloc CoreDecalData[128];
        uint count = 0;
        foreach (Decal decal in _decals) {

            if (!decal.Visible) {

                continue;

            }
            decal.Validate();
            entries[count++] = new CoreDecalData {

                material = decal.Material.Bind(this).DangerousHandle,
                transform = NativeModel.ToCoreTransformData(decal.Transform),
                opacity = decal.Opacity,
                normalThreshold = decal.NormalThreshold,
                shape = (CoreDecalShape)decal.Shape,
                sectorAngleDegrees = decal.SectorAngleDegrees,
                sectorDirectionDegrees = decal.SectorDirectionDegrees,
                layers = decal.Layers.Bits,
                useLayerDepth = decal.UseLayerDepth ? 1 : 0

            };

        }
        CoreException.ThrowIfFailed(NativeMethods.Core_SetDecals(Handle, count == 0 ? null : entries, count));

    }

}
