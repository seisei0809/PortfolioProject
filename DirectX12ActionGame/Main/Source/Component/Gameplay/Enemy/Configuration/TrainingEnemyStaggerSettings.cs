using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の怯み。
/// </summary>
public sealed class TrainingEnemyStaggerSettings {

    /// <summary>
    /// 被弾で怯む基本の秒数を取得または設定する。押し出しもこの秒数をかけて減速する。
    /// </summary>
    public float Seconds { get; set; } = 0.35f;
    /// <summary>
    /// この秒数以上の怯みをBreakとして表示する。
    /// </summary>
    public float BreakThreshold { get; set; } = 1.0f;

}
