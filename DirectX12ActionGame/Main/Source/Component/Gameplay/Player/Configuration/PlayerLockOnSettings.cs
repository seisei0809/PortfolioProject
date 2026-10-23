using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-onと攻撃時の自動旋回の距離。
/// </summary>
public sealed class PlayerLockOnSettings : IValidatable {

    /// <summary>
    /// Lock-onを開始できる距離を取得または設定する。
    /// </summary>
    public float Range { get; set; } = 15.0f;
    /// <summary>
    /// Lock-onを自動解除する距離を取得または設定する。nullなら距離による解除を行わない。
    /// </summary>
    public float? BreakRange { get; set; }
    /// <summary>
    /// Lock-onしていない時に、攻撃開始で近くの敵へ向く距離を取得または設定する。
    /// </summary>
    public float SoftLockRange { get; set; } = 4.0f;
    /// <summary>
    /// 対象を選ぶ点数で、距離（範囲に対する割合）から引く重みを取得または設定する。点数は「正面との一致度 − 割合 × 重み」。
    /// </summary>
    public float DistanceWeight { get; set; } = 0.5f;
    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: Range, path: path + ".range", inclusiveMinimum: false);
        if (BreakRange is float limit) {

            Number(value: limit, path: path + ".breakRange", minimum: Range);

        }
        Number(value: SoftLockRange, path: path + ".softLockRange");
        Number(value: DistanceWeight, path: path + ".distanceWeight");

    }

}
