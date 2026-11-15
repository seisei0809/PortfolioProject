using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンのClipを台本の時刻に切り替え、繰り返さないClipが次の合図より先に終わったら繰り返しのClipへ移す。
/// </summary>
internal sealed class DragonAnimationTrack : CinematicTrack {

    /// <summary>
    /// 再生するModelを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _model;
    /// <summary>
    /// Clipの合図の並びを保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicAnimationCue> _cues;
    /// <summary>
    /// 合図の間に終わったClipの後に繰り返すClipを保持する。空なら移さない。
    /// </summary>
    private readonly string _continueClip;
    /// <summary>
    /// 繰り返しのClipへ移す時の補間秒数を保持する。
    /// </summary>
    private readonly float _continueCrossfade;
    /// <summary>
    /// 台本の通常の補間秒数を保持する。
    /// </summary>
    private readonly float _crossfade;

    /// <summary>
    /// Modelと台本を受け取り、台本の補間秒数を掛ける。
    /// </summary>
    /// <param name="model">再生するModel</param>
    /// <param name="script">台本</param>
    internal DragonAnimationTrack(RiggedModelRenderer model, DragonCinematicScript script) {

        _model = model;
        _cues = script.DragonAnimations;
        _continueClip = script.ContinueClip;
        _continueCrossfade = script.ContinueCrossfade;
        _crossfade = script.AnimationCrossfade;
        model.SetAnimationCrossfade(_crossfade);

    }
    /// <summary>
    /// 区間に入った合図のClipを、合図の時刻から進んだ分だけ先へ送って再生する。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        foreach (CinematicAnimationCue cue in _cues) {

            if (cue.Time > from && cue.Time <= to) {

                _model.PlayAnimation(new AnimationPlayback { Clip = cue.Clip, Loop = cue.Loop, Speed = cue.Speed, Restart = true });
                float offset = cue.StartTime + (to - cue.Time) * cue.Speed;
                if (offset > 0.0f) {

                    _model.SetAnimationTime(offset);

                }

            }

        }

        // 最後の姿勢で止めず、繰り返しのClipへ移す。
        if (_continueClip.Length > 0 && _model.IsAnimationFinished() && _model.CurrentAnimation != _continueClip) {

            _model.SetAnimationCrossfade(_continueCrossfade);
            _model.PlayAnimation(new AnimationPlayback { Clip = _continueClip, Loop = true, Restart = true });
            _model.SetAnimationCrossfade(_crossfade);

        }

    }

}
