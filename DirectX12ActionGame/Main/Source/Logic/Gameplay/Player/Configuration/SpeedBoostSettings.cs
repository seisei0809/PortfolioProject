using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一定時間だけ攻撃と移動を速める補正と、追従するオーラの設定。
/// </summary>
public sealed class SpeedBoostSettings : IValidatable {

    /// <summary>
    /// 補正とオーラを維持するゲーム内の実時間秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// 通常・強攻撃の速度へ掛ける倍率を取得または設定する。
    /// </summary>
    public float AttackSpeedMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 入力で動く速度へ掛ける倍率を取得または設定する。
    /// </summary>
    public float MoveSpeedMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 所有者へ追従するEffekseerのPack内Pathを取得または設定する。
    /// </summary>
    public string AuraEffect { get; set; } = string.Empty;
    /// <summary>
    /// オーラを所有者の大きさへ合わせる倍率を取得または設定する。
    /// </summary>
    public float AuraScale { get; set; }
    /// <summary>
    /// 秒数・倍率・素材の参照を検証する。
    /// </summary>
    /// <param name="path">設定の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Duration, path + ".duration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(AttackSpeedMultiplier, path + ".attackSpeedMultiplier", 1.0f);
        SettingsValidation.Number(MoveSpeedMultiplier, path + ".moveSpeedMultiplier", 1.0f);
        SettingsValidation.Number(AuraScale, path + ".auraScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(AuraEffect) && AuraEffect.EndsWith(".efkefc",
            StringComparison.OrdinalIgnoreCase), path + ".auraEffect", ".efkefcのパスを指定してください。");

    }

}
