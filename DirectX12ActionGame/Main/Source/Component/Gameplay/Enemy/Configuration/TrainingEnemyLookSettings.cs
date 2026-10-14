using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の状態を示す色。
/// </summary>
public sealed class TrainingEnemyLookSettings {

    /// <summary>
    /// 予兆中のDiffuseColor（RGBA）を取得または設定する。
    /// </summary>
    public float[] TelegraphColor { get; set; } = [1.0f, 1.0f, 0.0f, 1.0f];
    /// <summary>
    /// 被弾した瞬間のDiffuseColor（RGBA）を取得または設定する。
    /// </summary>
    public float[] HitFlashColor { get; set; } = [1.0f, 1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Break中のDiffuseColor（RGBA）を取得または設定する。
    /// </summary>
    public float[] BreakColor { get; set; } = [0.0f, 0.0f, 1.0f, 1.0f];
    /// <summary>
    /// 被弾色を表示する秒数を取得または設定する。
    /// </summary>
    public float HitFlashSeconds { get; set; } = 0.1f;

}
