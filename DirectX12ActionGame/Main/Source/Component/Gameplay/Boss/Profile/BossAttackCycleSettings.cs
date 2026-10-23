namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常の攻撃を指定回数完了した後に必ず行う技の設定。
/// </summary>
public sealed class BossAttackCycleSettings {

    /// <summary>
    /// 完了させる攻撃行動の回数を取得または設定する。
    /// </summary>
    public int Every { get; set; }
    /// <summary>
    /// 回数到達後に行う攻撃IDを取得または設定する。
    /// </summary>
    public string AttackId { get; set; } = string.Empty;
    /// <summary>
    /// 回数と参照する技を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    /// <param name="attacks">定義済みの技</param>
    public void Validate(string path, List<BossAttackSettings> attacks) {

        SettingsValidation.Require(Every > 0, path + ".every", "positive count required");
        SettingsValidation.Require(attacks.Any(attack => attack.Id == AttackId), path + ".attackId", "known attack required");

    }

}
