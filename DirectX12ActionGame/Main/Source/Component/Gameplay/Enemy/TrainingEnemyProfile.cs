using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の調整値をまとめたJSON Asset。共通値、接近・攻撃の判断、怯み、色の演出、撃破演出を持つ。 攻撃そのものの時間設計（予兆・踏み込み・判定・Damage）は attackTimeline のAction Timelineに書く。
/// </summary>
public sealed class TrainingEnemyProfile {

    /// <summary>
    /// 共通の調整値（陣営、HP、重力、Colliderの高さなど）を取得または設定する。
    /// </summary>
    public CharacterSettings Character { get; set; } = new();
    /// <summary>
    /// 攻撃TimelineのPack内Pathを取得または設定する。
    /// </summary>
    public string AttackTimeline { get; set; } = "Timelines/Enemy/TrainingSlam.json";
    /// <summary>
    /// 接近・攻撃の判断の設定を取得または設定する。
    /// </summary>
    public TrainingEnemyAiSettings Ai { get; set; } = new();
    /// <summary>
    /// 怯みの設定を取得または設定する。
    /// </summary>
    public TrainingEnemyStaggerSettings Stagger { get; set; } = new();
    /// <summary>
    /// 状態を示す色の設定を取得または設定する。
    /// </summary>
    public TrainingEnemyLookSettings Look { get; set; } = new();
    /// <summary>
    /// 撃破演出の設定を取得または設定する。
    /// </summary>
    public TrainingEnemyDeathSettings Death { get; set; } = new();

    /// <summary>
    /// Pack内PathのProfileを読み込んで検証する。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのProfile</returns>
    public static TrainingEnemyProfile Load(AssetManager assets, string logicalPath) {

        TrainingEnemyProfile profile = DataSerializer.Load<TrainingEnemyProfile>(assets, logicalPath);
        profile.Validate(logicalPath);
        return profile;

    }

    /// <summary>
    /// 数値の範囲と必須項目を検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    private void Validate(string logicalPath) {

        if (Character is null || Ai is null || Stagger is null || Look is null || Death is null || string.IsNullOrWhiteSpace(AttackTimeline) || !float.IsFinite(Ai.ApproachSpeed) || Ai.ApproachSpeed < 0.0f || !float.IsFinite(Ai.AttackRange) || Ai.AttackRange <= 0.0f || !float.IsFinite(Ai.AggroRange) || Ai.AggroRange < Ai.AttackRange || !float.IsFinite(Ai.AttackInterval) || Ai.AttackInterval < 0.0f || !float.IsFinite(Ai.StopFactor) || Ai.StopFactor <= 0.0f || Ai.StopFactor > 1.0f || !float.IsFinite(Ai.AwareTurnSpeed) || Ai.AwareTurnSpeed < 0.0f || !float.IsFinite(Ai.UnawareTurnSpeed) || Ai.UnawareTurnSpeed < 0.0f || !float.IsFinite(Stagger.Seconds) || Stagger.Seconds < 0.0f || !float.IsFinite(Stagger.BreakThreshold) || Stagger.BreakThreshold < 0.0f || !float.IsFinite(Look.HitFlashSeconds) || Look.HitFlashSeconds < 0.0f || !float.IsFinite(Death.CrushSeconds) || Death.CrushSeconds <= 0.0f || !float.IsFinite(Death.CrushHeight) || Death.CrushHeight <= 0.0f || Death.CrushHeight > 1.0f || Look.TelegraphColor is not { Length: 4 } || Look.HitFlashColor is not { Length: 4 } || Look.BreakColor is not { Length: 4 } || !Look.TelegraphColor.Concat(Look.HitFlashColor).Concat(Look.BreakColor).All(float.IsFinite)) {

            throw new InvalidDataException($"Training enemy profile values are invalid: {logicalPath}");

        }

        AttackPatternRegistry.Validate(Ai.Type);
        Character.Validate(logicalPath);

    }

}
