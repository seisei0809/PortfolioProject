using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のStage反応だけを担当する。
/// </summary>
internal sealed class StageJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// stageの依存を保持する。
    /// </summary>
    private readonly TimeStopStageEffect _stage;
    /// <summary>
    /// motionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// settingsの依存を保持する。
    /// </summary>
    private readonly PlayerWitchTimeSettings _settings;

    /// <summary>
    /// 戦闘ボーナスを含まない既存の表示反応であることを取得する。
    /// </summary>
    public bool PresentationOnly => true;

    /// <summary>
    /// この反応の依存を受け取る。
    /// </summary>
    /// <param name = "stage">stageの依存</param>
    /// <param name = "motion">motionの依存</param>
    /// <param name = "settings">settingsの依存</param>
    internal StageJustDodgeReaction(TimeStopStageEffect stage, PlayerMotion motion, PlayerWitchTimeSettings settings) {

        _stage = stage;
        _motion = motion;
        _settings = settings;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        _stage.Begin(new Vector3(_motion.Position.X, _motion.GroundHeight, _motion.Position.Z), _settings.Seconds);

    }

}

