using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾した時の動き。
/// </summary>
public sealed class PlayerHitReactionSettings : IValidatable {

    /// <summary>
    /// 攻撃元と反対へ押し出される秒数を取得または設定する。距離は最初ほど大きく、徐々に弱まる。
    /// </summary>
    public float KnockbackSeconds { get; set; } = 0.25f;

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: KnockbackSeconds, path: path + ".knockbackSeconds", inclusiveMinimum: false);

    }

}
