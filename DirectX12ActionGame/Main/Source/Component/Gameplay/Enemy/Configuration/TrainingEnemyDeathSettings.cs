using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習用の敵の撃破演出。
/// </summary>
public sealed class TrainingEnemyDeathSettings {

    /// <summary>
    /// 縦に潰れきるまでの秒数を取得または設定する。
    /// </summary>
    public float CrushSeconds { get; set; } = 0.4f;
    /// <summary>
    /// 潰れた後の高さの、元に対する割合（0〜1）を取得または設定する。
    /// </summary>
    public float CrushHeight { get; set; } = 0.2f;

}
