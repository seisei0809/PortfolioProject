using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛んでいる弾の真下へ落とす影の見え方。高い所ほど薄く大きく、地面へ近いほど濃く小さくする。
/// </summary>
public sealed class ProjectileShadowSettings : IValidatable {

    /// <summary>
    /// 影の見え方の設定のPack内Path。全てのボスの飛び道具で共通に使う。
    /// </summary>
    internal const string AssetPath = "Decals/Boss/ProjectileShadow.json";

    /// <summary>
    /// 影がいちばん薄く大きくなる高さ（m）を取得または設定する。
    /// </summary>
    public float FarHeight { get; set; }
    /// <summary>
    /// 地面の近くでの不透明度を取得または設定する。
    /// </summary>
    public float NearOpacity { get; set; }
    /// <summary>
    /// FarHeightより高い所での不透明度を取得または設定する。
    /// </summary>
    public float FarOpacity { get; set; }
    /// <summary>
    /// FarHeightより高い所で、半径に掛ける倍率を取得または設定する。
    /// </summary>
    public float FarScale { get; set; }
    /// <summary>
    /// 投影の箱の高さ（m）を取得または設定する。段差や回廊の傾きにも影が乗るよう、地面の上下へ半分ずつ伸ばす。
    /// </summary>
    public float ProjectionHeight { get; set; }
    /// <summary>
    /// 影を落とす面の傾きの下限（面の法線と上向きの内積）を取得または設定する。壁へ影を伸ばさない。
    /// </summary>
    public float NormalThreshold { get; set; }

    /// <summary>
    /// 共通の設定を読み、検証して返す。
    /// </summary>
    /// <param name="assets">Packの読込口</param>
    /// <returns>検証済みの設定</returns>
    internal static ProjectileShadowSettings Load(AssetManager assets) {

        ProjectileShadowSettings settings = DataSerializer.Load<ProjectileShadowSettings>(assets, AssetPath);
        settings.Validate(AssetPath);
        return settings;

    }
    /// <summary>
    /// 高さ・不透明度・倍率の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(FarHeight, path + ".farHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(NearOpacity, path + ".nearOpacity", 0.0f, 1.0f);
        SettingsValidation.Number(FarOpacity, path + ".farOpacity", 0.0f, 1.0f);
        SettingsValidation.Number(FarScale, path + ".farScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ProjectionHeight, path + ".projectionHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(NormalThreshold, path + ".normalThreshold", 0.0f, 1.0f);

    }

}
