using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1種類の判定形へ割り当てるEffekseerの表示と、その表示担当を定義する。
/// </summary>
public sealed record BossAreaStyle : IValidatable {

    /// <summary>
    /// 対応する判定形のidを取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 登録された表示担当のtypeを取得または設定する。
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// 地形へ貼る境界のMaterial参照を取得または設定する。
    /// </summary>
    public string OutlineMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 地形へ貼る内側のMaterial参照を取得または設定する。
    /// </summary>
    public string FillMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 判定中に使う投影Material参照を取得または設定する。
    /// </summary>
    public string ImpactMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 別の予兆担当へ渡す投影Material参照を取得または設定する。
    /// </summary>
    public string PreviewMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 危険範囲の境界を描くEffectを取得または設定する。
    /// </summary>
    public string OutlineEffect { get; set; } = string.Empty;
    /// <summary>
    /// 予兆だけ別の表示担当にする場合の、登録された表示担当のtypeを取得または設定する。空なら予兆も同じ表示担当を使う。
    /// </summary>
    public string PreviewType { get; set; } = string.Empty;
    /// <summary>
    /// 予兆用の表示担当が使う境界のEffectを取得または設定する。PreviewTypeを指定した時に必須。
    /// </summary>
    public string PreviewEffect { get; set; } = string.Empty;
    /// <summary>
    /// 境界のEffectのFileが無い時に代わりに使うEffectを取得または設定する。空なら代用しない。
    /// </summary>
    public string FallbackEffect { get; set; } = string.Empty;
    /// <summary>
    /// 予兆だけでなく、判定の持続中も位置と形を表示するかを取得または設定する。
    /// </summary>
    public bool ShowDuringStrike { get; set; }
    /// <summary>
    /// 判定中の表示が補助範囲ではなく、波の壁など攻撃本体のEffectかを取得または設定する。
    /// </summary>
    public bool StrikeIsAttackEffect { get; set; }

    /// <summary>
    /// id・種類とEffectの参照を検証する。
    /// </summary>
    /// <param name="path">設定元の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Id, path + ".id");
        SettingsValidation.Require(BossAreaRegistry.Contains(Type), path + ".type", "未登録の攻撃範囲形式です。");
        bool materials = OutlineMaterial.Length > 0;
        string[] references = materials ? [OutlineMaterial, FillMaterial, ImpactMaterial] : [OutlineEffect];
        string extension = materials ? ".material.json" : ".efkefc";
        SettingsValidation.Require(references.All(value => !string.IsNullOrWhiteSpace(value) && value.EndsWith(extension,
            StringComparison.OrdinalIgnoreCase)), path, "範囲表示にはマテリアルまたはエフェクトの参照が必要です。");
        SettingsValidation.Require(PreviewType.Length == 0 || (BossAreaRegistry.Contains(PreviewType) && (PreviewEffect.EndsWith(".efkefc",
            StringComparison.OrdinalIgnoreCase) || PreviewMaterial.EndsWith(".material.json",
            StringComparison.OrdinalIgnoreCase))), path + ".previewType",
            "previewTypeには登録済みの型とマテリアルまたはエフェクトの参照が必要です。");
        SettingsValidation.Require(FallbackEffect.Length == 0 || FallbackEffect.EndsWith(".efkefc",
            StringComparison.OrdinalIgnoreCase), path + ".fallbackEffect", ".efkefcのパスを指定してください。");

    }

}
