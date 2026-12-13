namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 決めた時刻に1回だけ処理を行う合図の並びを再生する。合図の種類ごとの処理は生成時に受け取る。
/// </summary>
/// <typeparam name="TCue">合図の型</typeparam>
internal sealed class CinematicCueTrack<TCue> : CinematicTrack {

    /// <summary>
    /// 合図の並びを保持する。
    /// </summary>
    private readonly IReadOnlyList<TCue> _cues;
    /// <summary>
    /// 合図の時刻を取り出す関数を保持する。
    /// </summary>
    private readonly Func<TCue, float> _time;
    /// <summary>
    /// 合図を通過した時の処理を保持する。2つ目の引数は今の台本時刻。
    /// </summary>
    private readonly Action<TCue, float> _fire;

    /// <summary>
    /// 最後の合図から状態を再現する処理を保持する。単発イベントならnull。
    /// </summary>
    private readonly Action<TCue, float>? _restore;

    /// <summary>
    /// 合図の並びと、時刻の取り出し方と、通過した時の処理を受け取る。
    /// </summary>
    /// <param name="cues">合図の並び</param>
    /// <param name="time">合図の時刻を取り出す関数</param>
    /// <param name="fire">通過した時の処理</param>
    /// <param name="restore">指定時刻の状態を再現する処理</param>
    internal CinematicCueTrack(IReadOnlyList<TCue> cues, Func<TCue, float> time, Action<TCue, float> fire, Action<TCue, float>? restore = null) {

        _cues = cues;
        _time = time;
        _fire = fire;
        _restore = restore;

    }
    /// <summary>
    /// 指定時刻に最も近い合図の状態を表示する。
    /// </summary>
    /// <param name="time">表示する台本時刻</param>
    internal override void RestoreAt(float time) {

        if (_restore is not null && _cues.Where(cue => _time(cue) <= time).OrderBy(_time).LastOrDefault() is { } cue) {

            _restore(cue, time);

        }

    }
    /// <summary>
    /// 区間に入った合図を、並びの順に処理する。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        foreach (TCue cue in _cues) {

            float time = _time(cue);
            if (time > from && time <= to) {

                _fire(cue, to);

            }

        }

    }

}
