using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Damageの受付へ渡す変更不能な命中情報。
/// </summary>
public readonly record struct DamageInfo {

    /// <summary>
    /// 攻撃の発生元Characterを取得する。
    /// </summary>
    public required Character Source { get; init; }
    /// <summary>
    /// 減らすHPを取得する。
    /// </summary>
    public required float Damage { get; init; }
    /// <summary>
    /// World空間の吹き飛ばしを取得する。
    /// </summary>
    public required Vector3 Knockback { get; init; }
    /// <summary>
    /// 命中停止の秒数を取得する。
    /// </summary>
    public required float HitStop { get; init; }
    /// <summary>
    /// 強制怯みの秒数を取得する。
    /// </summary>
    public float Stagger { get; init; } = 0.0f;
    /// <summary>
    /// 通常怯みを発生させるかを取得する。
    /// </summary>
    public bool Flinch { get; init; } = true;
    /// <summary>
    /// 怯みの累積が足りなくても、攻撃中のスーパーアーマーの間でも、必ず怯ませるかを取得する（覚醒の一閃など）。
    /// 被弾の反応を受けない演出の状態は除く。
    /// </summary>
    public bool ForceFlinch { get; init; }
    /// <summary>
    /// 相手のBreakゲージの溜まりへ掛ける倍率を取得する。
    /// </summary>
    public float BreakScale { get; init; } = 1.0f;

    /// <summary>
    /// 命中時の固定Breakゲージ量を取得する。nullなら通常のダメージ比例式を使う。
    /// </summary>
    public float? BreakGain { get; init; }

    /// <summary>
    /// 通常怯みを有効にし、追加の怯み時間を0で初期化する。
    /// </summary>
    public DamageInfo() {

    }

}
