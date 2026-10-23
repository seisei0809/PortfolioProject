using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// デバフの共通識別子と表示素材を定義する。効果の実行は個々のデバフへ任せる。
/// </summary>
public sealed class DebuffDefinition : IValidatable {

    /// <summary>
    /// 種類を識別するIDを取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 表示するアイコンのAsset Pathを取得または設定する。
    /// </summary>
    public string Icon { get; set; } = string.Empty;
    /// <summary>
    /// アイコンへ掛けるRGBを取得または設定する。
    /// </summary>
    public float[] Color { get; set; } = [1, 1, 1];
    /// <summary>
    /// 表示を並べる順序を取得または設定する。
    /// </summary>
    public int Order { get; set; }
    /// <summary>
    /// 識別子・素材・有限の色を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        SettingsValidation.Text(Id, path + ".id");
        SettingsValidation.Text(Icon, path + ".icon");
        SettingsValidation.Require(Color is { Length: 3 } && Color.All(v => float.IsFinite(v) && v >= 0), path + ".color", "three nonnegative finite RGB values required");

    }

}
