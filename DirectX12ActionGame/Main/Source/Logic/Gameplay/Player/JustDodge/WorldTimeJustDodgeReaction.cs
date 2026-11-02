using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のWorldTime反応だけを担当する。
/// </summary>
internal sealed class WorldTimeJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// worldの依存を保持する。
    /// </summary>
    private readonly WorldTime? _world;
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
    /// <param name = "world">worldの依存</param>
    /// <param name = "settings">settingsの依存</param>
    internal WorldTimeJustDodgeReaction(WorldTime? world, PlayerWitchTimeSettings settings) {

        _world = world;
        _settings = settings;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        _world?.Slow(layer: _settings.Layer, scale: _settings.Scale,
            holdSeconds: _settings.Seconds - _settings.EaseSeconds, easeSeconds: _settings.EaseSeconds,
            exemptGroups: _settings.ExemptGroups);

    }

}

