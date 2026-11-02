using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスModelの接地基準と、コードから再生するClip名の設定。
/// </summary>
public sealed class BossModelSettings : IValidatable {

    /// <summary>
    /// Scale 1のModel原点から足裏までの高さ（Model空間、負の値）を取得または設定する。Sceneの拡大率を掛けて足元までの距離にする。
    /// </summary>
    public float FootLocalY { get; set; }
    /// <summary>
    /// 胴体の水平な中心とみなす骨の名前を取得または設定する。待機の姿勢でのこの骨の水平位置が、論理位置の真上へ来るよう表示をずらす。
    /// </summary>
    public string AnchorBone { get; set; } = string.Empty;
    /// <summary>
    /// ロックオンやカメラが狙う胸の骨の名前を取得または設定する。この骨の位置をAimPointにする。
    /// </summary>
    public string AimBone { get; set; } = string.Empty;
    /// <summary>
    /// 斧の頭の位置を示す骨の名前を取得または設定する。光と軌跡、せめぎあいの接点を追従させる。
    /// </summary>
    public string AxeBone { get; set; } = string.Empty;
    /// <summary>
    /// 顔の位置を示す骨の名前を取得または設定する。せめぎあいのカメラがボスの顔を映すために使う。
    /// </summary>
    public string FaceBone { get; set; } = string.Empty;
    /// <summary>
    /// Clipを切り替える時の補間秒数を取得または設定する。
    /// </summary>
    public float CrossfadeSeconds { get; set; } = 0.15f;
    /// <summary>
    /// 待機のClip名を取得または設定する。
    /// </summary>
    public string IdleClip { get; set; } = string.Empty;
    /// <summary>
    /// 歩きのClip名を取得または設定する。
    /// </summary>
    public string WalkClip { get; set; } = string.Empty;
    /// <summary>
    /// Break中に繰り返すClip名を取得または設定する。
    /// </summary>
    public string BreakLoopClip { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあい中に繰り返すClip名を取得または設定する。
    /// </summary>
    public string ClashLoopClip { get; set; } = string.Empty;
    /// <summary>
    /// 跳躍の空中で繰り返すClip名を取得または設定する。
    /// </summary>
    public string LeapAirClip { get; set; } = string.Empty;
    /// <summary>
    /// FBXにまだ無いClipの代わりに再生するClipの対応表（Clip名から代用Clip名）を取得または設定する。Clipが追加されたら対応を消す。
    /// </summary>
    public Dictionary<string, string> ClipFallbacks { get; set; } = [];
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(FootLocalY, $"{path}.footLocalY", float.NegativeInfinity, 0.0f);
        SettingsValidation.Number(CrossfadeSeconds, $"{path}.crossfadeSeconds");
        SettingsValidation.Text(AnchorBone, $"{path}.anchorBone");
        SettingsValidation.Text(AimBone, $"{path}.aimBone");
        SettingsValidation.Text(AxeBone, $"{path}.axeBone");
        SettingsValidation.Text(FaceBone, $"{path}.faceBone");
        SettingsValidation.Text(IdleClip, $"{path}.idleClip");
        SettingsValidation.Text(WalkClip, $"{path}.walkClip");
        SettingsValidation.Text(BreakLoopClip, $"{path}.breakLoopClip");
        SettingsValidation.Text(ClashLoopClip, $"{path}.clashLoopClip");
        SettingsValidation.Text(LeapAirClip, $"{path}.leapAirClip");
        SettingsValidation.Require(ClipFallbacks is not null && ClipFallbacks.All(pair => !string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value)),
            $"{path}.clipFallbacks", "アニメーション名の組を指定してください。");

    }

}
