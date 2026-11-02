using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のScreen反応だけを担当する。
/// </summary>
internal sealed class ScreenJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// screensの依存を保持する。
    /// </summary>
    private readonly ScreenEffectController? _screens;
    /// <summary>
    /// settingsの依存を保持する。
    /// </summary>
    private readonly PlayerJustDodgeSettings _settings;
    /// <summary>
    /// subjectの依存を保持する。
    /// </summary>
    private readonly GameObject _subject;

    /// <summary>
    /// 戦闘ボーナスを含まない既存の表示反応であることを取得する。
    /// </summary>
    public bool PresentationOnly => true;

    /// <summary>
    /// この反応の依存を受け取る。
    /// </summary>
    /// <param name = "screens">screensの依存</param>
    /// <param name = "settings">settingsの依存</param>
    /// <param name = "subject">subjectの依存</param>
    internal ScreenJustDodgeReaction(ScreenEffectController? screens, PlayerJustDodgeSettings settings, GameObject subject) {

        _screens = screens;
        _settings = settings;
        _subject = subject;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        if (_subject.GetComponent<Character>() is { } actor) {

            actor.Sounds?.Play("just_dodge_start", actor.Position);

        }

        if (!string.IsNullOrWhiteSpace(_settings.ScreenEffect)) {

            _screens?.Play(path: _settings.ScreenEffect, subject: _subject, durationSeconds: _settings.WitchTime.Seconds);

        }

    }

}

