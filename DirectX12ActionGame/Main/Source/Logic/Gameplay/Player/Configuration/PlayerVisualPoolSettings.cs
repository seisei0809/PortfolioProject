using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じ用途とParticle定義を指定数だけ確保する表示プールの設定。
/// </summary>
public sealed class PlayerVisualPoolSettings : IValidatable {

    /// <summary>
    /// スキルから参照する表示グループを取得または設定する。
    /// </summary>
    public string Group { get; set; } = string.Empty;
    /// <summary>
    /// 複製元のParticle定義を取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 起動時に確保する個体数を取得または設定する。
    /// </summary>
    public int Count { get; set; } = 1;

    /// <summary>
    /// 表示の参照先と確保数を検証する。
    /// </summary>
    /// <param name="path">設定の識別Path</param>
    public void Validate(string path) {

        SettingsValidation.Text(Group, path + ".group");
        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Require(Count > 0, path + ".count", "正の個数を指定してください。");

    }

}
