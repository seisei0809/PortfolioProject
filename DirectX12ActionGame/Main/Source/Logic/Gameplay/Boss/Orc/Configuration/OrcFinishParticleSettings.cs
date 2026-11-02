using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 属性ごとの放出表示と重ねて再生するネイティブ側の粒子を保持する。
/// </summary>
public sealed class OrcFinishParticleSettings : IValidatable {

    /// <summary>
    /// 飛行する既存個体へ適用するParticle JSONを取得または設定する。
    /// </summary>
    public string Flight { get; set; } = string.Empty;
    /// <summary>
    /// 追加の光の束へ適用するParticle JSONを取得または設定する。
    /// </summary>
    public string Barrage { get; set; } = string.Empty;
    /// <summary>
    /// 属性色に統一した周回中の表示Pathを取得または設定する。
    /// </summary>
    public string Gather { get; set; } = string.Empty;
    /// <summary>
    /// 外周から掌へ吸収する筋の属性色Particle JSONを取得または設定する。
    /// </summary>
    public string Absorption { get; set; } = string.Empty;
    /// <summary>
    /// 属性色の掌の光と流れのJSON一覧を取得または設定する。
    /// </summary>
    public List<string> Charge { get; set; } = [];
    /// <summary>
    /// 胸へ到達した一回だけ再生するParticle JSON一覧を取得または設定する。
    /// </summary>
    public List<string> Impact { get; set; } = [];
    /// <summary>
    /// 空でないJSON Pathを検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(!string.IsNullOrWhiteSpace(Flight) && Flight.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase), path + ".flight", "パーティクルJSONを指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(Barrage) && Barrage.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase), path + ".barrage", "パーティクルJSONを指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(Gather) && Gather.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase), path + ".gather", "パーティクルJSONを指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(Absorption) && Absorption.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase), path + ".absorption", "パーティクルJSONを指定してください。");
        SettingsValidation.Require(Charge is { Count: > 0 } && Charge.All(p => !string.IsNullOrWhiteSpace(p) && p.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase)), path + ".charge", "チャージ用のパーティクルJSONの層を指定してください。");
        SettingsValidation.Require(Impact is { Count: > 0 } && Impact.All(p => !string.IsNullOrWhiteSpace(p) && p.EndsWith(".json",
            StringComparison.OrdinalIgnoreCase)), path + ".impact", "パーティクルJSONの層を指定してください。");

    }

}
