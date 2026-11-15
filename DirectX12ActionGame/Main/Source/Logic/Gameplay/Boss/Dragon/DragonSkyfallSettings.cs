using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1本目のゲージの区切り「天墜」の設定。シネマティックの台本、隕石の雨、雨の後に下りてくる動きを持つ。
/// </summary>
public sealed class DragonSkyfallSettings : IValidatable {

    /// <summary>
    /// 空へ上がって溜め、爆発するまでのシネマティックの台本のPathを取得または設定する。
    /// </summary>
    public string Cinematic { get; set; } = string.Empty;
    /// <summary>
    /// シネマティックの後に降らせる隕石の雨の設定のPathを取得または設定する。
    /// </summary>
    public string Meteors { get; set; } = string.Empty;
    /// <summary>
    /// 雨の間に高空で繰り返すClip名を取得または設定する。
    /// </summary>
    public string RainClip { get; set; } = string.Empty;
    /// <summary>
    /// 最後の隕石が落ちてから下り始めるまでの秒数を取得または設定する。
    /// </summary>
    public float RainTail { get; set; }
    /// <summary>
    /// 下りてくる間のClip名を取得または設定する。
    /// </summary>
    public string DescendClip { get; set; } = string.Empty;
    /// <summary>
    /// 下りてくる秒数を取得または設定する。
    /// </summary>
    public float DescendSeconds { get; set; }
    /// <summary>
    /// 下りる先の、ステージの中央からの水平の距離（m）を取得または設定する。プレイヤーの反対側の上空へ下りる。
    /// </summary>
    public float DescendRadius { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonSkyfallSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DragonSkyfall.settings");
        DragonSkyfallSettings settings = DataSerializer.Load<DragonSkyfallSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Cinematic, path + ".cinematic");
        SettingsValidation.Text(Meteors, path + ".meteors");
        SettingsValidation.Text(RainClip, path + ".rainClip");
        SettingsValidation.Number(RainTail, path + ".rainTail", 0.0f);
        SettingsValidation.Text(DescendClip, path + ".descendClip");
        SettingsValidation.Number(DescendSeconds, path + ".descendSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(DescendRadius, path + ".descendRadius", 0.0f);

    }

}
