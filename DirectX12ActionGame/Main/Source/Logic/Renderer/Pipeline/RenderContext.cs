using System.Numerics;
using System.Runtime.InteropServices;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// DrawRenderersで描く物の種類を定義する。組み合わせて使う。
/// </summary>
[Flags]
public enum RendererKinds : uint {

    // 不透明で深度を書くModel。
    Opaque = 1,
    // 半透明・加算と、深度を書かない設定のパス。奥から順に描く。
    Transparent = 2,
    // Instancingで描く固定の配置（草木など）も含める。
    Instanced = 4,
    // 全て。
    All = Opaque | Transparent | Instanced

}

/// <summary>
/// DrawRenderersで場面以外から描くCameraの位置・向き・画角。
/// </summary>
/// <param name="Position">位置</param>
/// <param name="Forward">前方向</param>
/// <param name="Up">上方向</param>
/// <param name="FovYDegrees">縦の画角（度）</param>
/// <param name="NearZ">近い面の距離</param>
/// <param name="FarZ">遠い面の距離</param>
public readonly record struct RenderCamera(Vector3 Position, Vector3 Forward, Vector3 Up, float FovYDegrees, float NearZ, float FarZ);

/// <summary>
/// RenderPipelineが1Frameのパスを並べる先。並べたパスはFrameの終わりにまとめてCoreへ渡す。
/// 場面のパスはBeginScene〜EndScene、画面のパスはBeginScreen〜EndScreenの間に置き、順番の誤りはCoreが検証する。
/// </summary>
public sealed unsafe class RenderContext {

    /// <summary>
    /// 1Frameに並べられるパスの数の上限。
    /// </summary>
    public const int MaximumPassCount = 64;
    /// <summary>
    /// 1Frameに使える場面以外のCameraの数の上限。
    /// </summary>
    public const int MaximumCameraCount = 8;
    /// <summary>
    /// 同時に描ける色の描画先の数の上限。
    /// </summary>
    public const int MaximumColorTargets = 4;

    /// <summary>
    /// 今のFrameに並べたパス。
    /// </summary>
    private readonly CoreRenderPassData[] passes = new CoreRenderPassData[MaximumPassCount];
    /// <summary>
    /// 最後にCoreへ送ったパス。同じ並びなら送り直さない。
    /// </summary>
    private readonly CoreRenderPassData[] submitted = new CoreRenderPassData[MaximumPassCount];
    /// <summary>
    /// 今のFrameに並べたパスの数。
    /// </summary>
    private int count;
    /// <summary>
    /// 最後にCoreへ送ったパスの数。未送信は-1。
    /// </summary>
    private int submittedCount = -1;
    /// <summary>
    /// 今のFrameに加えた場面以外のCamera。
    /// </summary>
    private readonly CoreCameraData[] cameras = new CoreCameraData[MaximumCameraCount];
    /// <summary>
    /// 今のFrameに加えたCameraの数。
    /// </summary>
    private int cameraCount;
    /// <summary>
    /// 最後にCoreへ送ったCameraの数。
    /// </summary>
    private int submittedCameraCount;
    /// <summary>
    /// パスが使うMaterialを結び付けるCore。
    /// </summary>
    private readonly CoreRuntime core;

    /// <summary>
    /// 今のFrameに並べたパスの数を取得する。
    /// </summary>
    public int PassCount => count;

    /// <summary>
    /// 空のパスの並びを作る。
    /// </summary>
    /// <param name="core">パスが使うMaterialを結び付けるCore</param>
    internal RenderContext(CoreRuntime core) {

        this.core = core;

    }

    /// <summary>
    /// DrawRenderersで使う場面以外のCameraを加え、その番号（1から）を返す。Frameごとに加え直す。
    /// </summary>
    /// <param name="camera">Camera</param>
    /// <returns>DrawRenderersに渡す番号</returns>
    public int AddCamera(in RenderCamera camera) {

        if (cameraCount >= MaximumCameraCount) {

            throw new InvalidOperationException($"1Frameに使えるCameraは{MaximumCameraCount}個までです。");

        }
        CoreCameraData data = default;
        data.position[0] = camera.Position.X;
        data.position[1] = camera.Position.Y;
        data.position[2] = camera.Position.Z;
        data.forward[0] = camera.Forward.X;
        data.forward[1] = camera.Forward.Y;
        data.forward[2] = camera.Forward.Z;
        data.up[0] = camera.Up.X;
        data.up[1] = camera.Up.Y;
        data.up[2] = camera.Up.Z;
        data.fovYDegrees = camera.FovYDegrees;
        data.nearZ = camera.NearZ;
        data.farZ = camera.FarZ;
        cameras[cameraCount] = data;
        return ++cameraCount;

    }
    /// <summary>
    /// 後に続く汎用の命令（Blit／DrawRenderers）の描画先を1枚に切り替える。nullなら区間の既定（場面の色と深度、画面ならBack Bufferと場面の深度）。
    /// 次に標準のパスが来ると既定の描画先へ戻る。
    /// </summary>
    /// <param name="target">描画先。nullなら既定</param>
    /// <param name="clearColor">色を消すならtrue（描画先は透明の黒、既定は背景の色）</param>
    /// <param name="clearDepth">深度を消すならtrue</param>
    /// <param name="clearStencil">ステンシルを消すならtrue</param>
    /// <param name="stencilValue">ステンシルを消す値</param>
    public void SetRenderTarget(RenderTexture? target, bool clearColor = false, bool clearDepth = false, bool clearStencil = false,
        byte stencilValue = 0) {

        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_SetRenderTarget);
        pass.flags = ClearFlags(clearColor, clearDepth, clearStencil, stencilValue);
        pass.targets[0] = target is null ? null : target.DangerousHandle;
        Append(pass);

    }
    /// <summary>
    /// 後に続く汎用の命令の描画先を、複数の色（最大4枚、同じ大きさ）と深度へ切り替える。ShaderはSV_Target0から順に書く。
    /// </summary>
    /// <param name="colors">色の描画先（先頭から順）</param>
    /// <param name="depth">深度の描画先。nullなら先頭の色の描画先の深度</param>
    /// <param name="clearColor">色を消すならtrue</param>
    /// <param name="clearDepth">深度を消すならtrue</param>
    /// <param name="clearStencil">ステンシルを消すならtrue</param>
    /// <param name="stencilValue">ステンシルを消す値</param>
    public void SetRenderTargets(ReadOnlySpan<RenderTexture> colors, RenderTexture? depth = null, bool clearColor = false,
        bool clearDepth = false, bool clearStencil = false, byte stencilValue = 0) {

        if (colors.IsEmpty || colors.Length > MaximumColorTargets) {

            throw new ArgumentException($"色の描画先は1〜{MaximumColorTargets}枚で指定してください。", nameof(colors));

        }
        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_SetRenderTarget);
        pass.flags = ClearFlags(clearColor, clearDepth, clearStencil, stencilValue);
        for (int index = 0; index < colors.Length; ++index) {

            pass.targets[index] = colors[index].DangerousHandle;

        }
        pass.depthTarget = depth is null ? null : depth.DangerousHandle;
        Append(pass);

    }
    /// <summary>
    /// Materialの全画面Shaderを掛ける。Shaderはt0でsource（nullなら場面の色）、t1で場面の深度、space1でMaterialの任意名のTextureを読める。
    /// Materialにステンシルがあれば、描画先の深度のステンシルと比べて描く所を選ぶ。MaterialはPrepareForFullscreenで準備しておく。
    /// </summary>
    /// <param name="material">掛けるMaterial（独自のPixelShader）</param>
    /// <param name="source">t0で読む描画先。nullなら場面の色</param>
    /// <param name="target">描画先。nullなら今の描画先</param>
    public void Blit(Material material, RenderTexture? source = null, RenderTexture? target = null) {

        ArgumentNullException.ThrowIfNull(material);
        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_Blit);
        pass.material = material.Bind(core).DangerousHandle;
        pass.source = source is null ? null : source.DangerousHandle;
        pass.targets[0] = target is null ? null : target.DangerousHandle;
        Append(pass);

    }
    /// <summary>
    /// 指定のレイヤーのModelを今の描画先へ描く。kindsで不透明・半透明・Instancingの配置を選び、cameraで描くCameraを選ぶ。
    /// Materialを渡すと、そのShaderと値で描く（形を切り抜くTextureは元のまま）。描画先は深度を持つ物にする。
    /// </summary>
    /// <param name="layers">描くレイヤー（ビットの組）</param>
    /// <param name="kinds">描く物の種類</param>
    /// <param name="camera">AddCameraの番号。0なら場面のCamera</param>
    /// <param name="overrideMaterial">差し替えるMaterial。nullなら元のMaterial</param>
    public void DrawRenderers(LayerMask layers, RendererKinds kinds = RendererKinds.Opaque, int camera = 0,
        Material? overrideMaterial = null) {

        RequireLayers(layers);
        if ((kinds & (RendererKinds.Opaque | RendererKinds.Transparent)) == 0) {

            throw new ArgumentException("不透明か半透明を1つ以上指定してください。", nameof(kinds));

        }
        if (camera < 0 || camera > cameraCount) {

            throw new ArgumentOutOfRangeException(nameof(camera), "AddCameraで加えたCameraの番号か、0を指定してください。");

        }
        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_DrawRenderers, layers.Bits);
        pass.flags = (uint)kinds;
        pass.camera = (uint)camera;
        pass.material = overrideMaterial is null ? null : overrideMaterial.Bind(core).DangerousHandle;
        Append(pass);

    }

    /// <summary>
    /// 指定のレイヤーの物で平行光の影を描く。場面の開始より前に置く。
    /// </summary>
    /// <param name="layers">影を落とすレイヤー（ビットの組）</param>
    public void DrawShadows(LayerMask layers) {

        RequireLayers(layers);
        Add(CoreRenderPassType.CoreRenderPass_Shadows, layers.Bits);

    }
    /// <summary>
    /// 場面（HDR）の描画先と深度を消して、場面の描画を始める。
    /// </summary>
    public void BeginScene() => Add(CoreRenderPassType.CoreRenderPass_BeginScene);
    /// <summary>
    /// 空を描く。
    /// </summary>
    public void DrawSky() => Add(CoreRenderPassType.CoreRenderPass_Sky);
    /// <summary>
    /// 指定のレイヤーに属し、まだ描いていない不透明のModelを描く。レイヤーで分けたパスは深度を写す段になる。
    /// </summary>
    /// <param name="layers">描くレイヤー（ビットの組）</param>
    public void DrawOpaque(LayerMask layers) {

        RequireLayers(layers);
        Add(CoreRenderPassType.CoreRenderPass_OpaqueModels, layers.Bits);

    }
    /// <summary>
    /// 指定のレイヤーに属し、レイヤーで分けた段で描いていない不透明のModelを描く。段にはならない。
    /// </summary>
    /// <param name="layers">描くレイヤー（ビットの組）</param>
    public void DrawRemainingOpaque(LayerMask layers) {

        RequireLayers(layers);
        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_OpaqueModels, layers.Bits);
        pass.flags = 1u;
        Append(pass);

    }
    /// <summary>
    /// ここまでの不透明面の深度を、レイヤーの深度のSlotへ写す。MaterialはSlot0をt7、Slot1をt8で読める。
    /// </summary>
    /// <param name="slot">写す先のSlot</param>
    public void CaptureLayerDepth(int slot) {

        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        Add(CoreRenderPassType.CoreRenderPass_CaptureLayerDepth, (uint)slot);

    }
    /// <summary>
    /// 指定のレイヤーのデカールを、区間の既定の描画先（場面の色、画面ならBack Buffer）へ投影する。
    /// </summary>
    /// <param name="layers">投影するレイヤー（ビットの組）</param>
    public void DrawDecals(LayerMask layers) {

        RequireLayers(layers);
        Add(CoreRenderPassType.CoreRenderPass_Decals, layers.Bits);

    }
    /// <summary>
    /// 不透明面へ距離の霧を重ねる。
    /// </summary>
    public void DrawFog() => Add(CoreRenderPassType.CoreRenderPass_Fog);
    /// <summary>
    /// 指定のレイヤーの半透明・加算のModelと、深度を書かない設定のパスを奥から順に描く。
    /// </summary>
    /// <param name="layers">描くレイヤー（ビットの組）</param>
    public void DrawTransparent(LayerMask layers) {

        RequireLayers(layers);
        Add(CoreRenderPassType.CoreRenderPass_TransparentModels, layers.Bits);

    }
    /// <summary>
    /// Effekseerのエフェクトを描く。
    /// </summary>
    public void DrawEffekseer() => Add(CoreRenderPassType.CoreRenderPass_Effekseer);
    /// <summary>
    /// Coreの粒子を描く。
    /// </summary>
    public void DrawParticles() => Add(CoreRenderPassType.CoreRenderPass_Particles);
    /// <summary>
    /// 場面の描画を終える。
    /// </summary>
    public void EndScene() => Add(CoreRenderPassType.CoreRenderPass_EndScene);
    /// <summary>
    /// 場面の明るい所を抜き出してぼかす。Bloomが無効な設定では何もしない。
    /// </summary>
    public void DrawBloom() => Add(CoreRenderPassType.CoreRenderPass_Bloom);
    /// <summary>
    /// 画面（Back Buffer）を消して、画面の描画を始める。
    /// </summary>
    public void BeginScreen() => Add(CoreRenderPassType.CoreRenderPass_BeginScreen);
    /// <summary>
    /// 場面の色にBloomを重ねて、描画先（nullならBack Buffer）へ描く。画面効果は、この後のBlitで重ねる。
    /// </summary>
    /// <param name="target">描画先。nullならBack Buffer</param>
    public void ComposeScene(RenderTexture? target = null) {

        CoreRenderPassData pass = Pass(CoreRenderPassType.CoreRenderPass_ComposeScene);
        pass.targets[0] = target is null ? null : target.DangerousHandle;
        Append(pass);

    }
    /// <summary>
    /// 物理の当たり判定の線を描く。表示が無効なら何も描かない。
    /// </summary>
    public void DrawPhysicsDebug() => Add(CoreRenderPassType.CoreRenderPass_PhysicsDebug);
    /// <summary>
    /// SpriteとTextを描く。
    /// </summary>
    public void DrawSprites() => Add(CoreRenderPassType.CoreRenderPass_Sprites);
    /// <summary>
    /// Debug UIを表示中なら描く。
    /// </summary>
    public void DrawDebugUi() => Add(CoreRenderPassType.CoreRenderPass_DebugUi);
    /// <summary>
    /// 画面の描画を終える。並びの最後に置く。
    /// </summary>
    public void EndScreen() => Add(CoreRenderPassType.CoreRenderPass_EndScreen);

    /// <summary>
    /// 次のFrameの並びを始めるために、並べたパスを空にする。
    /// </summary>
    internal void Clear() {

        count = 0;
        cameraCount = 0;

    }
    /// <summary>
    /// 並べたパスが前に送った並びと違う時だけ、Coreへ送って検証させる。
    /// </summary>
    /// <param name="core">送り先のCore</param>
    internal void Submit(CoreRuntime core) {

        // Cameraは毎Frame動くので、使った時と使わなくなった時に送る。
        if (cameraCount > 0 || submittedCameraCount > 0) {

            core.SetRenderCameras(cameras.AsSpan(0, cameraCount));
            submittedCameraCount = cameraCount;

        }

        if (count == submittedCount &&
            MemoryMarshal.AsBytes(passes.AsSpan(0, count)).SequenceEqual(MemoryMarshal.AsBytes(submitted.AsSpan(0, count)))) {

            return;

        }
        core.SetRenderPasses(passes.AsSpan(0, count));
        passes.AsSpan(0, count).CopyTo(submitted);
        submittedCount = count;

    }

    /// <summary>
    /// 描くレイヤーが空でないことを確かめる。
    /// </summary>
    /// <param name="layers">描くレイヤー</param>
    private static void RequireLayers(LayerMask layers) {

        if (layers.Bits == 0) {

            throw new ArgumentException("描くレイヤーを1つ以上指定してください。", nameof(layers));

        }

    }
    /// <summary>
    /// 描画先の切り替えで消す物のビットを作る。
    /// </summary>
    /// <param name="clearColor">色を消すか</param>
    /// <param name="clearDepth">深度を消すか</param>
    /// <param name="clearStencil">ステンシルを消すか</param>
    /// <param name="stencilValue">ステンシルを消す値</param>
    /// <returns>消す物のビット</returns>
    private static uint ClearFlags(bool clearColor, bool clearDepth, bool clearStencil, byte stencilValue) =>
        (clearColor ? 1u : 0u) | (clearDepth ? 2u : 0u) | (clearStencil ? 4u : 0u) | ((uint)stencilValue << 8);
    /// <summary>
    /// 種類と引数だけを持つパスを作る。
    /// </summary>
    /// <param name="type">パスの種類</param>
    /// <param name="argument">種類ごとの引数</param>
    /// <returns>パス</returns>
    private static CoreRenderPassData Pass(CoreRenderPassType type, uint argument = 0) => new() { type = type, argument = argument };
    /// <summary>
    /// 種類と引数だけのパスを並びの最後へ加える。
    /// </summary>
    /// <param name="type">パスの種類</param>
    /// <param name="argument">種類ごとの引数</param>
    private void Add(CoreRenderPassType type, uint argument = 0) => Append(Pass(type, argument));
    /// <summary>
    /// パスを並びの最後へ加える。
    /// </summary>
    /// <param name="pass">加えるパス</param>
    private void Append(in CoreRenderPassData pass) {

        if (count >= MaximumPassCount) {

            throw new InvalidOperationException($"1Frameに並べられるパスは{MaximumPassCount}個までです。");

        }
        passes[count++] = pass;

    }

}
