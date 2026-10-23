using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃破（とどめのせめぎあいに成功した後）の演出設定。
/// </summary>
public sealed class BossFinishSettings : IValidatable {

    /// <summary>
    /// 空中フィニッシュの設定を取得または設定する。
    /// </summary>
    public BossAerialFinishSettings Aerial { get; set; } = new();
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Part(Aerial, $"{path}.aerial");

    }

}
