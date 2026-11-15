namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登録した音をTimelineの時刻で再生する。
/// </summary>
internal sealed class SoundEventHandler : TimelineEventHandler<SoundTimelineEvent> {

    /// <summary>
    /// イベントの登録名を取得する。
    /// </summary>
    public override string Type => "sound";

    /// <summary>
    /// 再生する音の登録名を検証する。
    /// </summary>
    /// <param name="value">音イベント</param>
    /// <param name="path">診断用の設定位置</param>
    protected override void ValidateData(SoundTimelineEvent value, string path) {

        SettingsValidation.Text(value.Cue, path + ".cue");
        SettingsValidation.Number(value.Duration, path + ".duration", 0);

    }
    /// <summary>
    /// 音の共通再生先へ一回の発音を渡す。
    /// </summary>
    /// <param name="context">発火時の所有者</param>
    /// <param name="value">音イベント</param>
    protected override void ExecuteData(TimelineEventContext context,
        SoundTimelineEvent value) {

        if (value.Duration > 0) {

            CharacterAudio audio = context.Owner.GameObject.GetComponent<CharacterAudio>()
                ?? throw new InvalidDataException("時間を指定した音にはCharacterAudioが必要です。");
            audio.PlayFor(value.Cue, value.Duration / context.PlaybackSpeed, context.EffectOrigin);

        }
        else {

            context.Owner.Sounds?.Play(value.Cue, context.EffectOrigin ?? context.Owner.Position);

        }

    }

}
