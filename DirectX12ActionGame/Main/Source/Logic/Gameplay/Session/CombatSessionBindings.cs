using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決した戦闘者をまとめる。
/// </summary>
internal sealed class CombatSessionBindings {

    /// <summary>
    /// プレイヤーの戦闘者を取得する。
    /// </summary>
    internal required ICombatant Player { get; init; }
    /// <summary>
    /// 現在の段階の計測可否を問い合わせるボスを保持する。
    /// </summary>
    internal required BossController[] Bosses { get; init; }

}
