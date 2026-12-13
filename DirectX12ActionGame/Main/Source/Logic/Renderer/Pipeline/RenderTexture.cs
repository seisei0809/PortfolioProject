using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ゲーム側の描画先の色の形式を定義する。値はCoreの形式の番号と同じ。
/// </summary>
public enum RenderTextureFormat {

    // 8bitずつのRGBA。画面へ出す前の効果の受け渡しに使う。
    Rgba8 = 0,
    // 16bit浮動小数のRGBA。場面と同じHDR。
    Rgba16Float = 1,
    // 32bit浮動小数のRGBA。
    Rgba32Float = 2,
    // 16bit浮動小数のRG。速度や法線の2成分などに使う。
    Rg16Float = 3,
    // 16bit浮動小数の1成分。
    R16Float = 4,
    // 32bit浮動小数の1成分。
    R32Float = 5,
    // 8bitの1成分。
    R8 = 6

}

/// <summary>
/// ゲーム側が作る描画先。大きさを0にすると画面の大きさに倍率を掛けた大きさになり、画面の大きさが変わるとCoreが作り直す。
/// RenderContext.SetRenderTarget／Blit／DrawRenderersの描画先にし、Material.SetTextureやBlitのsourceで別のパスから読む。
/// </summary>
public sealed unsafe class RenderTexture : IDisposable {

    /// <summary>
    /// CoreのHandle。破棄後はnull。
    /// </summary>
    private void* handle;

    /// <summary>
    /// 深度とステンシルも持つかを取得する。RenderContext.DrawRenderersで描くには深度が要る。
    /// </summary>
    public bool WithDepth { get; }
    /// <summary>
    /// 色の形式を取得する。
    /// </summary>
    public RenderTextureFormat Format { get; }
    /// <summary>
    /// CoreのHandleを取得する。破棄後は例外を投げる。
    /// </summary>
    internal void* DangerousHandle => handle != null ? handle : throw new ObjectDisposedException(nameof(RenderTexture));

    /// <summary>
    /// 描画先を作る。
    /// </summary>
    /// <param name="core">作る先のCore</param>
    /// <param name="format">色の形式</param>
    /// <param name="withDepth">深度とステンシルも持つならtrue</param>
    /// <param name="width">幅。0なら画面の幅に倍率を掛けた幅</param>
    /// <param name="height">高さ。0なら画面の高さに倍率を掛けた高さ</param>
    /// <param name="screenScale">画面の大きさに掛ける倍率（0より大きく4以下）</param>
    public RenderTexture(CoreRuntime core, RenderTextureFormat format = RenderTextureFormat.Rgba16Float, bool withDepth = false,
        uint width = 0, uint height = 0, float screenScale = 1.0f) {

        ArgumentNullException.ThrowIfNull(core);
        if ((width == 0) != (height == 0)) {

            throw new ArgumentException("幅と高さは両方を指定するか、両方を0にしてください。");

        }
        WithDepth = withDepth;
        Format = format;
        handle = core.CreateRenderTexture(new CoreRenderTextureDesc {

            width = width,
            height = height,
            screenScale = screenScale,
            colorFormat = (CoreRenderTextureFormat)format,
            depthFormat = withDepth ? CoreDepthFormat.CoreDepthFormat_Depth32Stencil8 : CoreDepthFormat.CoreDepthFormat_None

        });

    }
    /// <summary>
    /// 描画先を破棄する。
    /// </summary>
    public void Dispose() {

        if (handle == null) {

            return;

        }
        NativeMethods.RenderTexture_Destroy(handle);
        handle = null;

    }

}
