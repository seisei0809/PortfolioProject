using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のAfterimage反応だけを担当する。
/// </summary>
internal sealed class AfterimageJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// trailの依存を保持する。
    /// </summary>
    private readonly AfterimageTrail _trail;

    /// <summary>
    /// 戦闘ボーナスを含まない既存の表示反応であることを取得する。
    /// </summary>
    public bool PresentationOnly => true;

    /// <summary>
    /// この反応の依存を受け取る。
    /// </summary>
    /// <param name = "trail">trailの依存</param>
    internal AfterimageJustDodgeReaction(AfterimageTrail trail) {

        _trail = trail;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        _trail.Begin();

    }

}

