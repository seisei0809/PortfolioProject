using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 時間を止めてから元の速さへ戻すまでの実時間を保持する。
/// </summary>
public sealed class TimeStopTiming : IValidatable {

    /// <summary>
    /// 時間を止めたまま保つ秒数を取得または設定する。
    /// </summary>
    public float HoldSeconds { get; set; }
    /// <summary>
    /// 時間の速さを元に戻すまでの秒数を取得または設定する。
    /// </summary>
    public float RecoverSeconds { get; set; }
    /// <summary>
    /// 停止の瞬間に強調する音を取得または設定する。空なら音量補正を行わない。
    /// </summary>
    public string Sound { get; set; } = string.Empty;
    /// <summary>
    /// 時間停止中に専用音以外へ掛ける音量倍率を取得または設定する。
    /// </summary>
    public float AudioBackgroundGain { get; set; }
    /// <summary>
    /// 停止が明けてからほかの音を戻すまでの秒数を取得または設定する。
    /// </summary>
    public float AudioFadeInSeconds { get; set; }

    /// <summary>
    /// 保持と復帰の秒数を検証する。
    /// </summary>
    /// <param name="path">設定元の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(HoldSeconds, path + ".holdSeconds", 0.0f);
        SettingsValidation.Number(RecoverSeconds, path + ".recoverSeconds", 0.0f);
        SettingsValidation.NotNull(Sound, path + ".sound", "効果音の識別子を指定してください。");
        SettingsValidation.Number(AudioBackgroundGain, path + ".audioBackgroundGain", 0.0f, 1.0f);
        SettingsValidation.Number(AudioFadeInSeconds, path + ".audioFadeInSeconds", 0.0f);

    }
    /// <summary>
    /// 時間停止の開始と同時に、専用音を鳴らしてほかの音を抑える。
    /// </summary>
    /// <param name="boss">音の再生先を持つボス</param>
    /// <param name="owner">演出の所有元</param>
    internal void PlaySound(BossController boss, object owner) {

        if (Sound.Length > 0) {

            boss.Sounds?.PlayWithFocus(owner, Sound, boss.Player.AimPoint, HoldSeconds, AudioFadeInSeconds, AudioBackgroundGain);

        }

    }

}
