using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のSkillBonus反応だけを担当する。
/// </summary>
internal sealed class SkillBonusJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// skillsの依存を保持する。
    /// </summary>
    private readonly PlayerSkills _skills;
    /// <summary>
    /// elementsの依存を保持する。
    /// </summary>
    private readonly PlayerElementController _elements;

    /// <summary>
    /// この反応の依存を受け取る。
    /// </summary>
    /// <param name = "skills">skillsの依存</param>
    /// <param name = "elements">elementsの依存</param>
    internal SkillBonusJustDodgeReaction(PlayerSkills skills, PlayerElementController elements) {

        _skills = skills;
        _elements = elements;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        _skills.OnJustDodge(attacker, _elements.Current.Id);

    }

}

