using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 画像全体または角度による切り出しを選ぶ種類を定義する。
/// </summary>
public enum DecalShape {

    Texture,
    Sector

}

/// <summary>
/// 通常Scene内か、画面効果後に投影するかを定義する。
/// </summary>
public enum DecalRenderLayer {

    Scene,
    AfterPostProcess

}

/// <summary>
/// 共有Materialと投影箱、画像の切り出し方を持つ表示を管理する。
/// </summary>
public sealed class Decal : IDisposable {

    /// <summary>
    /// この表示の登録先Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 二重解除を防ぐ破棄状態を保持する。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// 投影に使用する共有Materialを取得する。
    /// </summary>
    public Material Material { get; }
    /// <summary>
    /// 箱の中心・回転角・各辺の長さを取得する。TextureはローカルXZへ投影する。
    /// </summary>
    public Transform Transform { get; } = new();
    /// <summary>
    /// 表示するかを取得または設定する。
    /// </summary>
    public bool Visible { get; set; } = true;
    /// <summary>
    /// 投影する描画段階を取得または設定する。
    /// </summary>
    public DecalRenderLayer RenderLayer { get; set; }
    /// <summary>
    /// MaterialのAlphaへ掛ける0〜1の不透明度を取得または設定する。
    /// </summary>
    public float Opacity { get; set; } = 1;
    /// <summary>
    /// 投影箱の上方向と面の法線の内積の下限を取得または設定する。0以上1未満。
    /// </summary>
    public float NormalThreshold { get; set; } = 0.5f;
    /// <summary>
    /// 画像全体を投影するか、角度で扇形に切り出すかを取得または設定する。
    /// </summary>
    public DecalShape Shape { get; set; }
    /// <summary>
    /// 扇形の全開き角を0〜360度で取得または設定する。
    /// </summary>
    public float SectorAngleDegrees { get; set; } = 360;
    /// <summary>
    /// 箱内の+Zを0度とする中心方向角を取得または設定する。
    /// </summary>
    public float SectorDirectionDegrees { get; set; }
    /// <summary>
    /// 準備済みMaterialから独立した投影表示を登録する。
    /// </summary>
    /// <param name="core">表示先Core</param>
    /// <param name="material">Decal Shaderを使う共有Material</param>
    public Decal(CoreRuntime core, Material material) {

        ArgumentNullException.ThrowIfNull(core);
        ArgumentNullException.ThrowIfNull(material);
        material.PrepareForDecal(core);
        _core = core;
        Material = material;
        core.RegisterDecal(this);

    }
    /// <summary>
    /// 表示だけを解除し、共有Materialの所有権は変更しない。
    /// </summary>
    public void Dispose() {

        if (!_disposed) {

            _core.UnregisterDecal(this);
            _disposed = true;
            Visible = false;

        }

    }

    /// <summary>
    /// Nativeへ渡す前に投影箱と表示係数を検証する。
    /// </summary>
    internal void Validate() {

        ObjectDisposedException.ThrowIf(_disposed, this);
        Transform.Validate();
        // 投影箱の各辺は0.001m以上にする。NaNの判定は従来どおり通過させる。
        SettingsValidation.Require(Transform.Scale.All(value => !(value < 0.001f)), "decal.scale", "each side must be at least 0.001m");
        SettingsValidation.Number(Opacity, "decal.opacity", 0.0f, 1.0f);
        SettingsValidation.Number(NormalThreshold, "decal.normalThreshold", 0.0f, 1.0f, inclusiveMaximum: false);
        SettingsValidation.Require(Enum.IsDefined(Shape), "decal.shape", "defined shape required");
        SettingsValidation.Number(SectorAngleDegrees, "decal.sectorAngleDegrees", 0.0f, 360.0f);
        SettingsValidation.Finite(SectorDirectionDegrees, "decal.sectorDirectionDegrees");
        SettingsValidation.Require(Enum.IsDefined(RenderLayer), "decal.renderLayer", "defined render layer required");

    }

}
