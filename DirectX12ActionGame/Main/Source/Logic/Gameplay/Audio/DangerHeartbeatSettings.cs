using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 体力が少ない時と瀕死の時に切り替える心音と画面効果を保持する。
/// </summary>
public sealed class DangerHeartbeatSettings : IValidatable {

    /// <summary>
    /// 弱い心音が始まる体力割合を取得または設定する。
    /// </summary>
    public float WarningRatio { get; set; }
    /// <summary>
    /// 強い心音が始まる体力割合を取得または設定する。
    /// </summary>
    public float CriticalRatio { get; set; }
    /// <summary>
    /// 弱い心音の打点での画面の濃さを取得または設定する。
    /// </summary>
    public float WarningOpacity { get; set; }
    /// <summary>
    /// 瀕死時の体力に応じた濃さを求める基準を取得または設定する。
    /// </summary>
    public float CriticalOpacityReferenceRatio { get; set; }
    /// <summary>
    /// 体力がゼロに近い時の不透明度を取得または設定する。
    /// </summary>
    public float MaximumOpacity { get; set; }
    /// <summary>
    /// 弱い心音の設定を取得または設定する。
    /// </summary>
    public HeartbeatLoopSettings Warning { get; set; } = new();
    /// <summary>
    /// 強い心音の設定を取得または設定する。
    /// </summary>
    public HeartbeatLoopSettings Critical { get; set; } = new();

    /// <summary>
    /// 体力の境界・濃さ・音源の打点を確認する。
    /// </summary>
    /// <param name="path">設定ファイルのパス</param>
    public void Validate(string path) {

        SettingsValidation.Number(WarningRatio, path + ".warningRatio", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(CriticalRatio, path + ".criticalRatio", 0.0f, WarningRatio, inclusiveMinimum: false);
        SettingsValidation.Number(CriticalOpacityReferenceRatio, path + ".criticalOpacityReferenceRatio", CriticalRatio, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(WarningOpacity, path + ".warningOpacity", 0.0f, 1.0f);
        SettingsValidation.Number(MaximumOpacity, path + ".maximumOpacity", 0.0f, 1.0f);
        SettingsValidation.Part(Warning, path + ".warning");
        SettingsValidation.Part(Critical, path + ".critical");

    }

}
