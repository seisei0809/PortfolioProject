using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineイベントが使う演出・攻撃サービスを、種類ごとの明示的な項目として保持する。
/// </summary>
internal sealed class TimelineEventServices {

    /// <summary>
    /// Cameraへ揺れや寄りを渡す先を保持する。Cameraを持たない組立ではnull。
    /// </summary>
    internal ICameraImpulseSink? Camera { get; set; }
    /// <summary>
    /// 地面や周囲の指定位置へEffectを生成する窓口。
    /// </summary>
    internal EffectSpawner? Effects { get; set; }
    /// <summary>
    /// Effekseerの演出を生成する担当を保持する。
    /// </summary>
    internal EffekseerSpawner? Effekseer { get; set; }
    /// <summary>
    /// 画面全体の効果を再生する担当を保持する。
    /// </summary>
    internal ScreenEffectController? Screens { get; set; }
    /// <summary>
    /// Player本人の表情を要求する担当を保持する。Playerでない組立ではnull。
    /// </summary>
    internal PlayerExpressionSource? Expressions { get; set; }
    /// <summary>
    /// 妖精の発射と命中を担当する攻撃サービスを保持する。妖精を持たない組立ではnull。
    /// </summary>
    internal FairyAttackService? Fairies { get; set; }
    /// <summary>
    /// ボスの攻撃判定を開始する追跡担当を保持する。ボス以外ではnull。
    /// </summary>
    internal BossStrikeTracker? Strikes { get; set; }
    /// <summary>
    /// ボスの飛び道具の管理を取得または設定する。
    /// </summary>
    internal BossProjectileTracker? Projectiles { get; set; }

}
