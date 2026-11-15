using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 回廊にとまる条件、専用姿勢で行う攻撃回数と離陸までの時間を定義する。
/// </summary>
public sealed class DragonPerchSettings : IValidatable {

    /// <summary>
    /// ホバーを終えた時に回廊へとまる確率（0〜1）を取得または設定する。外の回廊へ降りた時に決める。
    /// </summary>
    public float Chance { get; set; }
    /// <summary>
    /// とまり始める段階の番号（0始まり）を取得または設定する。これより前の段階ではとまらない。
    /// </summary>
    public int MinimumStage { get; set; }
    /// <summary>
    /// とまる回廊の番号（lanesの並び、0始まり）を取得または設定する。
    /// </summary>
    public int Lane { get; set; }
    /// <summary>
    /// とまっている間の攻撃の回数の下限を取得または設定する。
    /// </summary>
    public int MinimumAttacks { get; set; } = 1;
    /// <summary>
    /// とまっている間の攻撃の回数の上限を取得または設定する。
    /// </summary>
    public int MaximumAttacks { get; set; } = 1;
    /// <summary>
    /// とまっていられる秒数の上限を取得または設定する。過ぎたら攻撃が残っていても飛び立つ。
    /// </summary>
    public float MaximumSeconds { get; set; }

    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Chance, path + ".chance", 0.0f, 1.0f);
        SettingsValidation.Require(MinimumStage >= 0, path + ".minimumStage", "0以上を指定してください。");
        SettingsValidation.Require(Lane >= 0, path + ".lane", "0以上を指定してください。");
        SettingsValidation.Require(MinimumAttacks >= 1, path + ".minimumAttacks", "1以上を指定してください。");
        SettingsValidation.Require(MaximumAttacks >= MinimumAttacks, path + ".maximumAttacks", "minimumAttacks以上を指定してください。");
        SettingsValidation.Number(MaximumSeconds, path + ".maximumSeconds", 0.0f, inclusiveMinimum: false);

    }

}
