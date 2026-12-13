using Seisei3DActionGame.Audio;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の音を鳴らし、終了時刻を持つ音の寿命とフェードを管理する。
/// </summary>
internal sealed class CinematicSoundTrack : CinematicTrack {

    /// <summary>
    /// 効果音ごとの再生所有元を保持する。
    /// </summary>
    private readonly Dictionary<CinematicSoundCue, object> active = [];
    /// <summary>
    /// 台本の発音地点を評価する座標系を保持する。
    /// </summary>
    private readonly BossCinematicStage stage;
    /// <summary>
    /// 再生する音の合図を時刻順に保持する。
    /// </summary>
    private readonly CinematicSoundCue[] cues;

    /// <summary>
    /// 台本の発音地点と合図を受け取る。
    /// </summary>
    /// <param name="stage">発音地点を評価する座標系</param>
    /// <param name="cues">音の合図</param>
    internal CinematicSoundTrack(BossCinematicStage stage, IEnumerable<CinematicSoundCue> cues) {

        this.stage = stage;
        this.cues = cues.OrderBy(cue => cue.Time).ToArray();

    }
    /// <summary>
    /// 通過した音を鳴らし、持続する音の位置と音量を台本時刻から更新する。
    /// </summary>
    /// <param name="from">前の台本時刻</param>
    /// <param name="to">現在の台本時刻</param>
    internal override void Advance(float from, float to) {

        if (stage.Boss.Sounds is not { } sounds) {

            return;

        }
        foreach (CinematicSoundCue cue in cues) {

            if (cue.Time <= from || cue.Time > to) {

                continue;

            }
            if (cue.Music) {

                sounds.SetSceneMusic(stage.Boss.Scene, cue.Cue, replace: true);

            }
            else if (cue.RecoveryAccent) {

                sounds.PlayRecoveryAccent(cue.Cue, stage.Point(cue.Anchor));

            }
            else if (cue.Stop == 0.0f) {

                sounds.Play(cue.Cue, stage.Point(cue.Anchor));

            }
            else if (to < cue.Stop) {

                active.Add(cue, new object());

            }

        }
        foreach ((CinematicSoundCue cue, object owner) in active.ToArray()) {

            if (to >= cue.Stop) {

                sounds.StopOwner(owner);
                active.Remove(cue);
                continue;

            }
            float gain = cue.FadeOutSeconds > 0.0f ? Math.Clamp((cue.Stop - to) / cue.FadeOutSeconds, 0.0f, 1.0f) : 1.0f;
            sounds.SetOwned(cue.Cue, owner, true, stage.Point(cue.Anchor), gain);

        }

    }
    /// <summary>
    /// 途中で演出が終わったら、このトラックの持続音を止める。
    /// </summary>
    internal override void Stop() {

        SoundPlayer? sounds = stage.Boss.Sounds;
        foreach (object owner in active.Values) {

            sounds?.StopOwner(owner);

        }
        active.Clear();

    }

}
