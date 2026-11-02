using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1回の発射（1つのFairyイベント）で妖精たちが共有する値。軌跡の部品はここから必要な値を取り出す。
/// </summary>
internal sealed class FairyVolley {

    /// <summary>
    /// 命中の共通情報（イベント・Damage・演出の倍率・攻撃方向）を保持する。相手と位置は到着ごとに入れ替える。
    /// </summary>
    public required FairyHit Template { get; init; }
    /// <summary>
    /// 攻撃元のCharacterを取得する。
    /// </summary>
    public required Character Owner { get; init; }
    /// <summary>
    /// 届く範囲にいる相手を取得する。届かない時はnull。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// 相手がいない時の目標位置を取得する。
    /// </summary>
    public required Vector3 FixedPoint { get; init; }
    /// <summary>
    /// 横薙ぎの箱を置く中心を取得する。
    /// </summary>
    public required Vector3 HitCenter { get; init; }
    /// <summary>
    /// 横薙ぎの箱の向き（Y回転、度）を取得する。
    /// </summary>
    public required float HitYaw { get; init; }
    /// <summary>
    /// 満タンの薙ぎの幅・間隔の倍率を取得する。通常は1。
    /// </summary>
    public required float SweepScale { get; init; }
    /// <summary>
    /// 爪の残像のEffectのPathを取得する。空なら残像を出さない。
    /// </summary>
    public required string TrailPath { get; init; }
    /// <summary>
    /// Effectを発生させる送り先を取得する。
    /// </summary>
    public required EffectSpawner? Effects { get; init; }
    /// <summary>
    /// 到着時の命中処理を取得する。
    /// </summary>
    public required FairyHitResolver Resolver { get; init; }
    /// <summary>
    /// イベント定義を取得する。
    /// </summary>
    public FairyTimelineEvent TimelineEvent => Template.TimelineEvent;
    /// <summary>
    /// 演出の大きさの倍率を取得する。
    /// </summary>
    public float EffectScale => Template.EffectScale;
    /// <summary>
    /// 相手の現在の狙い位置を求める。相手が無効なら固定位置を使う。
    /// </summary>
    /// <returns>目標位置</returns>
    public Vector3 TargetPoint() => Target is not null && Target.IsRuntimeReady ? Target.AimPoint : FixedPoint;
    /// <summary>
    /// 妖精が1体到着した時の命中処理へ、相手と位置を入れて渡す。
    /// </summary>
    /// <param name = "target">命中させる相手</param>
    /// <param name = "position">命中位置のWorld座標</param>
    /// <param name = "isLast">この発射の中で最後の妖精か</param>
    public void Arrive(Character? target, Vector3 position,
        bool isLast) => Resolver.Resolve(Template with { Target = target, Position = position, IsLast = isLast });

}
