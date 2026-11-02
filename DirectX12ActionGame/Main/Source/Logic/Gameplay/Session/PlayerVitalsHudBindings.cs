using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決した表示部品と帯の計算をまとめる。
/// </summary>
internal sealed class PlayerVitalsHudBindings {

    /// <summary>
    /// 読み取り専用のプレイヤーの表示窓口を取得または設定する。
    /// </summary>
    internal required PlayerStatusPresenter Player { get; init; }
    /// <summary>
    /// HPの本体のスプライトを取得または設定する。
    /// </summary>
    internal required SpriteRenderer Health { get; init; }
    /// <summary>
    /// HPの遅れて減る帯のスプライトを取得または設定する。
    /// </summary>
    internal required SpriteRenderer Trail { get; init; }
    /// <summary>
    /// スタミナのスプライトを取得または設定する。
    /// </summary>
    internal required SpriteRenderer Stamina { get; init; }
    /// <summary>
    /// 回避の必要残量を示す白線のスプライトを取得または設定する。
    /// </summary>
    internal required SpriteRenderer StaminaThreshold { get; init; }
    /// <summary>
    /// Sceneに設定されたスタミナの色を取得または設定する。点滅の基準に使う。
    /// </summary>
    internal required Vector4 StaminaColor { get; init; }
    /// <summary>
    /// HPの遅れて減る帯の計算を取得または設定する。
    /// </summary>
    internal required TrailingGauge HealthTrail { get; init; }

}
