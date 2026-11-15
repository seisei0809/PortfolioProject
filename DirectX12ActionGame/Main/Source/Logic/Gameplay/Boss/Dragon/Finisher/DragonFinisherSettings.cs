using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中での溜め・入力待ち・妖精の連射から勝利へ進むドラゴンの撃破演出の設定。
/// </summary>
public sealed class DragonFinisherSettings : IValidatable {

    /// <summary>
    /// 撃破の演出の台本のPathを取得または設定する。
    /// </summary>
    public string Cinematic { get; set; } = string.Empty;
    /// <summary>
    /// 台本の後に再生する勝利の演出のTimelineのPathを取得または設定する。
    /// </summary>
    public string VictoryTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 入力待ちの合図名を取得または設定する。
    /// </summary>
    public string InputMarker { get; set; } = string.Empty;
    /// <summary>
    /// 妖精の集合を始める台本の合図名を取得または設定する。
    /// </summary>
    public string ChargeMarker { get; set; } = string.Empty;
    /// <summary>
    /// 集合開始から最初の命中まで鳴らすループ音を取得または設定する。
    /// </summary>
    public string ChargeSound { get; set; } = string.Empty;
    /// <summary>
    /// 腕を突き出した姿勢を保持する台本の合図名を取得または設定する。
    /// </summary>
    public string ReleaseHoldMarker { get; set; } = string.Empty;
    /// <summary>
    /// オークと共通の、腕を突き出すClip名を取得または設定する。
    /// </summary>
    public string ReleaseClip { get; set; } = string.Empty;
    /// <summary>
    /// 連射中に保持する、Clip内の秒数を取得または設定する。
    /// </summary>
    public float ReleasePoseAt { get; set; }
    /// <summary>
    /// ボタンの画面中央からのずれを取得または設定する。
    /// </summary>
    public float[] PromptOffset { get; set; } = [0.0f, 120.0f];
    /// <summary>
    /// 背後から連射する妖精の設定を取得または設定する。
    /// </summary>
    public DragonFinisherSwarmSettings Swarm { get; set; } = new();
    /// <summary>
    /// 妖精に押し戻される最後のブレスの設定を取得または設定する。
    /// </summary>
    public DragonFinisherBreathSettings Breath { get; set; } = new();

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonFinisherSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DragonFinisher.settings");
        DragonFinisherSettings settings = DataSerializer.Load<DragonFinisherSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Cinematic, path + ".cinematic");
        SettingsValidation.Text(VictoryTimeline, path + ".victoryTimeline");
        SettingsValidation.Text(InputMarker, path + ".inputMarker");
        SettingsValidation.Text(ChargeMarker, path + ".chargeMarker");
        SettingsValidation.Text(ChargeSound, path + ".chargeSound");
        SettingsValidation.Text(ReleaseHoldMarker, path + ".releaseHoldMarker");
        SettingsValidation.Text(ReleaseClip, path + ".releaseClip");
        SettingsValidation.Number(ReleasePoseAt, path + ".releasePoseAt", 0.0f);
        SettingsValidation.Require(PromptOffset is { Length: 2 } && PromptOffset.All(float.IsFinite), path + ".promptOffset", "有限の数値2個を指定してください。");
        SettingsValidation.NotNull(Swarm, path + ".swarm", "妖精の連射設定を指定してください。");
        Swarm.Validate(path + ".swarm");
        SettingsValidation.NotNull(Breath, path + ".breath", "最後のブレスの表示を指定してください。");
        Breath.Validate(path + ".breath");

    }

}
