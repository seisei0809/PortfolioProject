using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態の撃破の設定。結末の台本と、体を消す合図、勝利の構えを持つ。
/// </summary>
public sealed class DemonGodFinisherSettings : IValidatable {

    /// <summary>
    /// 結末の台本のPathを取得または設定する。
    /// </summary>
    public string Script { get; set; } = string.Empty;
    /// <summary>
    /// 体を消す（光になりきる）合図の名前を取得または設定する。
    /// </summary>
    public string VanishMarker { get; set; } = "vanish";
    /// <summary>
    /// プレイヤーの勝利の構えのTimelineのPathを取得または設定する。
    /// </summary>
    public string VictoryTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 頭から消えていく描き消しを始める合図の名前を取得または設定する。
    /// </summary>
    public string DissolveMarker { get; set; } = "dissolve";
    /// <summary>
    /// 光輪が砕けて飾りを外す合図の名前を取得または設定する。描き消しの前に置く。
    /// </summary>
    public string HaloMarker { get; set; } = "halo";
    /// <summary>
    /// 最後の一閃の前に止めて、覚醒と同じ操作の入力を待つ合図の名前を取得または設定する。
    /// </summary>
    public string FinalPromptMarker { get; set; } = "finalPrompt";
    /// <summary>
    /// 頭から足元まで消えきる秒数を取得または設定する。
    /// </summary>
    public float DissolveSeconds { get; set; }
    /// <summary>
    /// 消えていく境目に沿って動かす白い粒子のエフェクトのPathを取得または設定する。
    /// </summary>
    public string DissolveEffect { get; set; } = string.Empty;
    /// <summary>
    /// 描き消しのMaterialと境目の光の設定を取得または設定する（空中神殿の登場の描き出しと同じ形）。
    /// </summary>
    public WarpFormingSettings Dissolve { get; set; } = new();

    /// <summary>
    /// JSONを読み、値を検証して返す。
    /// </summary>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="path">設定のPath</param>
    /// <returns>読み込んだ設定</returns>
    public static DemonGodFinisherSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DemonGodFinisher.settings");
        DemonGodFinisherSettings settings = DataSerializer.Load<DemonGodFinisherSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(Script, path + ".script");
        SettingsValidation.Text(VanishMarker, path + ".vanishMarker");
        SettingsValidation.Text(VictoryTimeline, path + ".victoryTimeline");
        SettingsValidation.Text(DissolveMarker, path + ".dissolveMarker");
        SettingsValidation.Text(HaloMarker, path + ".haloMarker");
        SettingsValidation.Text(FinalPromptMarker, path + ".finalPromptMarker");
        SettingsValidation.Number(DissolveSeconds, path + ".dissolveSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(DissolveEffect, path + ".dissolveEffect");
        Dissolve.Validate(path + ".dissolve");

    }

}
