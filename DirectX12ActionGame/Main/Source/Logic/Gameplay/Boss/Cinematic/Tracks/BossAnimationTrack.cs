using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスのClipを台本の時刻に切り替え、繰り返さないClipが次の合図より先に終わったら繰り返しのClipへ移す。
/// </summary>
internal sealed class BossAnimationTrack : CinematicTrack {

    /// <summary>
    /// 再生するModelを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _model;
    /// <summary>
    /// ボスが通常の行動でも使うAnimator。台本のClipにも同じ時間グループを適用する。
    /// </summary>
    private readonly PlayerAnimator _animator;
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
    /// <param name="animator">ボスのAnimator</param>
    /// <param name="model">再生するModel</param>
    /// <param name="script">台本</param>
    internal BossAnimationTrack(PlayerAnimator animator, RiggedModelRenderer model, BossCinematicScript script) {

        _animator = animator;
        _model = model;
        _cues = script.DragonAnimations;
        _continueClip = script.ContinueClip;
        _continueCrossfade = script.ContinueCrossfade;
        _crossfade = script.AnimationCrossfade;

    }
    /// <summary>
    /// 区間に入った合図のClipを、合図の時刻から進んだ分だけ先へ送って再生する。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        foreach (CinematicAnimationCue cue in _cues) {

            if (cue.Time > from && cue.Time <= to) {

                Apply(cue, to);

            }

        }

        // 最後の姿勢で止めず、繰り返しのClipへ移す。
        if (_continueClip.Length > 0 && _model.IsAnimationFinished() && _model.CurrentAnimation != _continueClip) {

            _animator.Play(new AnimationPlayback { Clip = _continueClip, Loop = true, Restart = true, Crossfade = _continueCrossfade });

        }

    }
    /// <summary>
    /// 指定時刻で有効なClipを選び、合図から進んだ位置の姿勢を表示する。
    /// </summary>
    /// <param name="time">表示する台本時刻</param>
    internal override void RestoreAt(float time) {

        if (_cues.Where(cue => cue.Time <= time).OrderBy(cue => cue.Time).LastOrDefault() is { } cue) {

            Apply(cue, time, sample: true);

        }

    }

    /// <summary>
    /// 合図から進んだ分をClipの再生位置へ反映する。
    /// </summary>
    /// <param name="cue">再生するClipの合図</param>
    /// <param name="time">現在の台本時刻</param>
    /// <param name="sample">補間を進めず指定時刻の姿勢を直接取るか</param>
    private void Apply(CinematicAnimationCue cue, float time, bool sample = false) {

        AnimationPlayback playback = new() { Clip = cue.Clip, Loop = cue.Loop, Speed = cue.Speed, Restart = true, Crossfade = sample ? 0.0f : _crossfade };
        float offset = cue.StartTime + (time - cue.Time) * cue.Speed;
        if (sample || offset > 0.0f) {

            _animator.PlayFrom(playback, offset);

        }
        else {

            _animator.Play(playback);

        }

    }

}
