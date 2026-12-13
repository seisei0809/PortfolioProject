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
    /// 属するレイヤー（ビットの組）を取得または設定する。描画パイプラインのDrawDecalsは指定のレイヤーのデカールを投影する。
    /// </summary>
    public LayerMask Layers { get; set; } = 1u;
    /// <summary>
    /// 人物を除いた面の深度（レイヤーの深度のSlot1）で投影先を選ぶかを取得または設定する。
    /// 場面を描き終えた後に投影するデカールが、人物の上に乗らないようにする時に使う。
    /// </summary>
    public bool UseLayerDepth { get; set; }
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

        ArgumentValidation.NotNull(core);
        ArgumentValidation.NotNull(material);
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

        ArgumentValidation.NotDisposed(_disposed, this);
        Transform.Validate();
        // 投影箱の各辺は0.001m以上にする。NaNは後段の入力検証へ渡す。
        SettingsValidation.Require(Transform.Scale.All(value => !(value < 0.001f)), "decal.scale", "各辺は0.001m以上にしてください。");
        SettingsValidation.Number(Opacity, "decal.opacity", 0.0f, 1.0f);
        SettingsValidation.Number(NormalThreshold, "decal.normalThreshold", 0.0f, 1.0f, inclusiveMaximum: false);
        SettingsValidation.Require(Enum.IsDefined(Shape), "decal.shape", "定義済みの形状を指定してください。");
        SettingsValidation.Number(SectorAngleDegrees, "decal.sectorAngleDegrees", 0.0f, 360.0f);
        SettingsValidation.Finite(SectorDirectionDegrees, "decal.sectorDirectionDegrees");
        SettingsValidation.Require(Layers.Bits != 0, "decal.layers", "レイヤーを1つ以上指定してください。");

    }

}
