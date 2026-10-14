using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の間、Player以外の時間を遅くする設定。
/// </summary>
public sealed class PlayerWitchTimeSettings : IValidatable {

    /// <summary>
    /// WorldTimeへ登録する減速Layerの名前を取得または設定する。
    /// </summary>
    public string Layer { get; set; } = "justDodge";
    /// <summary>
    /// 遅くしている間の時間倍率（0〜1）を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = float.NaN;
    /// <summary>
    /// 遅くし始めてから通常へ戻り終わるまでの正の秒数を取得または設定する。画面効果の実再生秒数も兼ねる。
    /// </summary>
    public float Seconds { get; set; } = float.NaN;
    /// <summary>
    /// 終わりで通常の速さへなめらかに戻る秒数を取得または設定する。Seconds以下。
    /// </summary>
    public float EaseSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 遅くしない時間Group名の一覧を取得または設定する。Player自身のGroupを入れる。
    /// </summary>
    public List<string> ExemptGroups { get; set; } = ["player"];

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Text(Layer, path + ".layer");
        Require(ExemptGroups is not null && !ExemptGroups.Any(string.IsNullOrWhiteSpace), path + ".exemptGroups", "group names required");
        Number(value: Scale, path: path + ".scale", maximum: 1);
        Number(value: Seconds, path: path + ".seconds", inclusiveMinimum: false);
        Number(value: EaseSeconds, path: path + ".easeSeconds", maximum: Seconds);

    }

}
