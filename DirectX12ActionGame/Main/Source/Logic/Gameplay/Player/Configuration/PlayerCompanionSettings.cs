using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーに属する妖精の共通飛行設定と番号別の配置を保持する。
/// </summary>
public sealed class PlayerCompanionSettings : IValidatable {

    /// <summary>
    /// 初期Particle定義を取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 周回半径を取得または設定する。
    /// </summary>
    public float Radius { get; set; }
    /// <summary>
    /// 待機位置への追従速度を取得または設定する。
    /// </summary>
    public float Sharpness { get; set; }
    /// <summary>
    /// 命中点を通り抜ける距離を取得または設定する。
    /// </summary>
    public float PassDistance { get; set; }
    /// <summary>
    /// 帰還時間を秒で取得または設定する。
    /// </summary>
    public float ReturnSeconds { get; set; }
    /// <summary>
    /// 発射時のParticleフラグを取得または設定する。
    /// </summary>
    public string StrikeFlag { get; set; } = string.Empty;
    /// <summary>
    /// 到着時のParticleフラグを取得または設定する。
    /// </summary>
    public string ArriveFlag { get; set; } = string.Empty;
    /// <summary>
    /// 番号順の個体配置を取得または設定する。
    /// </summary>
    public List<PlayerCompanionSlot> Slots { get; set; } = [];

    /// <summary>
    /// 共通の飛行値と全番号の設定を検証する。
    /// </summary>
    /// <param name="path">設定の識別Path</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Number(Radius, path + ".radius");
        SettingsValidation.Number(Sharpness, path + ".sharpness", inclusiveMinimum: false);
        SettingsValidation.Number(PassDistance, path + ".passDistance");
        SettingsValidation.Number(ReturnSeconds, path + ".returnSeconds", inclusiveMinimum: false);
        SettingsValidation.Text(StrikeFlag, path + ".strikeFlag");
        SettingsValidation.Text(ArriveFlag, path + ".arriveFlag");
        SettingsValidation.Require(Slots is { Count: > 0 } && Slots.All(slot => slot is not null), path + ".slots", "妖精のスロットを指定してください。");
        for (int index = 0; index < Slots.Count; ++index) {

            Slots[index].Validate($"{path}.slots[{index}]");

        }

    }

}
