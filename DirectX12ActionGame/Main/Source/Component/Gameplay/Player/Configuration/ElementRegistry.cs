using Seisei3DActionGame.Data;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// JSON順に属性を保持し、IDで解決する一覧。
/// </summary>
public sealed class ElementRegistry : List<ElementDefinition> {

    /// <summary>
    /// 登録済みの属性を取得する。
    /// </summary>
    /// <param name = "id">登録対象を識別するID</param>
    /// <returns>属性定義</returns>
    public ElementDefinition Get(string id) => DataValidation.Required(this.SingleOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)), $"Unknown element ID: {id}");
    /// <summary>
    /// 一覧の存在・IDの一意性・開始属性の参照を検証する。
    /// </summary>
    /// <param name = "startElement">開始時の属性ID</param>
    /// <param name = "path">一覧の設定Path</param>
    public void Validate(string startElement, string path) {

        SettingsValidation.Require(Count > 0 && this.All(e => e is not null), path, "non-empty element settings required");
        SettingsValidation.Require(this.Select(e => e.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Count, path, "unique element IDs required");
        SettingsValidation.Require(this.Any(e => string.Equals(e.Id, startElement, StringComparison.OrdinalIgnoreCase)), path, "registered startElement required");

    }

}
