namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// IDと登録されたTypeで読み込むスキル設定の共通契約。
/// </summary>
public abstract class SkillSettings {

    /// <summary>
    /// スキルのIdを取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// スキルのTypeを取得または設定する。
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// スキルのAllowInAirを取得または設定する。
    /// </summary>
    public bool AllowInAir { get; set; }
    /// <summary>
    /// 用途名からSkillVisualのgroup名への対応を取得または設定する。
    /// </summary>
    public Dictionary<string, string> VisualGroups { get; set; } = [];
    /// <summary>
    /// このスキルが付与するデバフの定義を返す。HUDの準備もこの一覧を使う。
    /// </summary>
    /// <returns>付与する種類の定義</returns>
    public virtual IEnumerable<DebuffDefinition> DebuffDefinitions() => [];
    /// <summary>
    /// 表情名と、この設定が持つイベントの表情参照を検証する。
    /// </summary>
    /// <param name = "face">Morphを合成して表情とまばたきを適用する部品</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public virtual void ValidateExpressions(FaceSettings face, string path) {

    }
    /// <summary>
    /// 共通の参照と数値の有限性を検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public virtual void Validate(string path, PlayerDamageSettings damage) {

        SettingsValidation.Text(Id, $"{path}.id");
        SettingsValidation.Text(Type, $"{path}.type");
        SettingsValidation.NotNull(VisualGroups, $"{path}.visualGroups", "visual groups required");
        SettingsValidation.Require(VisualGroups.All(p => !string.IsNullOrWhiteSpace(p.Key) && !string.IsNullOrWhiteSpace(p.Value)), $"{path}.visualGroups", "group keys and values must be non-empty");


    }

}
