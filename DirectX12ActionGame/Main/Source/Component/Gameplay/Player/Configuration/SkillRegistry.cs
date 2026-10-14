namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキル設定の一覧とIDの整合性検証を担当する。
/// </summary>
public sealed class SkillRegistry : List<SkillSettings> {

    /// <summary>
    /// 空の一覧、欠落した設定、重複IDを拒否する。
    /// </summary>
    /// <param name = "path">一覧の設定Path</param>
    public void Validate(string path) {

        SettingsValidation.Require(Count > 0 && this.All(s => s is not null), path, "non-empty skill settings required");
        SettingsValidation.Require(this.Select(s => s.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Count, path, "unique skill IDs required");

    }

}
