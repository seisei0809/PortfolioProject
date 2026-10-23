using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 画面効果から色を保護する対象の選別を定義する。
/// </summary>
public sealed class FocusSettings : IValidatable {

    /// <summary>
    /// 自身を保護するかを取得または設定する。
    /// </summary>
    public bool IncludeOwner { get; set; }
    /// <summary>
    /// 現在Lock-onしている対象を距離によらず保護するかを取得または設定する。
    /// </summary>
    public bool IncludeLockedTarget { get; set; }
    /// <summary>
    /// 周囲の異陣営Actorを保護する距離を取得または設定する。
    /// </summary>
    public float EnemyRadius { get; set; } = float.NaN;
    /// <summary>
    /// owner / opponentの役割で参照する表示設定を取得または設定する。
    /// </summary>
    public Dictionary<string, FocusAppearanceSettings> Appearances { get; set; } = [];
    /// <summary>
    /// 所有者に適用する表示設定のIDを取得または設定する。
    /// </summary>
    public string OwnerAppearance { get; set; } = string.Empty;
    /// <summary>
    /// 対戦相手に適用する表示設定のIDを取得または設定する。
    /// </summary>
    public string OpponentAppearance { get; set; } = string.Empty;
    /// <summary>
    /// 選別範囲の欠落と不正値を拒否する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.NotNull(Appearances, $"{path}.appearances", "appearances required");
        SettingsValidation.Text(OwnerAppearance, $"{path}.ownerAppearance");
        SettingsValidation.Text(OpponentAppearance, $"{path}.opponentAppearance");
        SettingsValidation.Require(Appearances.ContainsKey(OwnerAppearance), $"{path}.ownerAppearance", "owner appearance must exist in appearances");
        SettingsValidation.Require(Appearances.ContainsKey(OpponentAppearance), $"{path}.opponentAppearance", "opponent appearance must exist in appearances");

        foreach ((string role, FocusAppearanceSettings appearance) in Appearances) {

            if (appearance is null) {

                throw new InvalidDataException($"Missing focus appearance {role}: {path}");

            }

            appearance.Validate($"{path}.appearances.{role}");

        }

        SettingsValidation.Number(EnemyRadius, $"{path}.enemyRadius", 0.0f, inclusiveMinimum: false);

    }

}
