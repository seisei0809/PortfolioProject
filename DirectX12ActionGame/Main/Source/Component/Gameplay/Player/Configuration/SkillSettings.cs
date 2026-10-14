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
    /// 表情名と、この設定が持つイベントの表情参照を検証する。
    /// </summary>
    /// <param name = "face">Morphを合成して表情とまばたきを適用する部品</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public virtual void ValidateExpressions(FaceSettings face, string path) {

        foreach (System.Reflection.PropertyInfo property in GetType().GetProperties()) {

            if (property.GetValue(this)is IEnumerable<TimelineEvent> events) {

                face.ValidateEvents(events, path + "." + property.Name);

            }

        }

    }
    /// <summary>
    /// 共通の参照と数値の有限性を検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public virtual void Validate(string path, PlayerDamageSettings damage) {

        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(Type) || VisualGroups is null || VisualGroups.Any(p => string.IsNullOrWhiteSpace(p.Key) || string.IsNullOrWhiteSpace(p.Value))) {

            throw new InvalidDataException($"Invalid skill identity/groups: {path}");

        }

        foreach (System.Reflection.PropertyInfo property in GetType().GetProperties()) {

            if (property.PropertyType == typeof(float) && !float.IsFinite((float)property.GetValue(this)!)) {

                throw new InvalidDataException($"Non-finite skill value {property.Name}: {path}");

            }

        }

    }

}
