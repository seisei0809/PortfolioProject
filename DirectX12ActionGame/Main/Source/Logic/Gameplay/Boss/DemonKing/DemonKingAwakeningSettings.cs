using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第1形態から第2形態への覚醒の設定。倒れる台本・覚醒の台本・勝利の構えと、割り込む時刻を持つ。
/// </summary>
public sealed class DemonKingAwakeningSettings : IValidatable {

    /// <summary>
    /// 王が倒れる台本のPathを取得または設定する。
    /// </summary>
    public string FallScript { get; set; } = string.Empty;
    /// <summary>
    /// 王が覚醒して光の柱が天井を突き破る台本のPathを取得または設定する。
    /// </summary>
    public string AwakenScript { get; set; } = string.Empty;
    /// <summary>
    /// プレイヤーの勝利の構えのTimelineのPathを取得または設定する。
    /// </summary>
    public string VictoryTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 偽の勝利でピースを見せた瞬間に鳴らす効果音を取得または設定する。
    /// </summary>
    public string PeaceSound { get; set; } = string.Empty;
    /// <summary>
    /// 勝利の構えがピースに届いてから、覚醒の異変を始めるまでの秒数を取得または設定する。
    /// </summary>
    public float AfterPeaceSeconds { get; set; }
    /// <summary>
    /// 天井と周りを破壊後へ差し替える、覚醒の台本の合図の名前を取得または設定する。
    /// </summary>
    public string SwapMarker { get; set; } = "swap";

    /// <summary>
    /// JSONを読み、値を検証して返す。
    /// </summary>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="path">設定のPath</param>
    /// <returns>読み込んだ設定</returns>
    public static DemonKingAwakeningSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DemonKingAwakening.settings");
        DemonKingAwakeningSettings settings = DataSerializer.Load<DemonKingAwakeningSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(FallScript, path + ".fallScript");
        SettingsValidation.Text(AwakenScript, path + ".awakenScript");
        SettingsValidation.Text(VictoryTimeline, path + ".victoryTimeline");
        SettingsValidation.Text(PeaceSound, path + ".peaceSound");
        SettingsValidation.Number(AfterPeaceSeconds, path + ".afterPeaceSeconds", 0.0f);
        SettingsValidation.Text(SwapMarker, path + ".swapMarker");

    }

}
