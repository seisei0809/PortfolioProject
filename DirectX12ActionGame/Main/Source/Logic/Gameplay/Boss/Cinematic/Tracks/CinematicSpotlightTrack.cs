namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の区間の間、プレイヤーのCharacterSpotlightを点け、周りを暗くしてプレイヤーだけを浮かび上がらせる。
/// 暗さの立ち上がりと戻りはCharacterSpotlightが受け持ち、このトラックは区間の内か外かだけを伝える。
/// </summary>
internal sealed class CinematicSpotlightTrack : CinematicTrack {

    /// <summary>
    /// 指定時刻の状態を再現する対象であることを示す。
    /// </summary>
    internal override bool RestoresStateAtTime => true;

    /// <summary>
    /// 浮かび上がらせる区間の並びを保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicSpotlightCue> _cues;
    /// <summary>
    /// 点け消しするプレイヤーの部品を保持する。プレイヤーに付いていなければnull。
    /// </summary>
    private readonly CharacterSpotlight? _spotlight;

    /// <summary>
    /// 区間とプレイヤーの部品を受け取る。
    /// </summary>
    /// <param name="cues">浮かび上がらせる区間</param>
    /// <param name="spotlight">プレイヤーの部品</param>
    internal CinematicSpotlightTrack(IReadOnlyList<CinematicSpotlightCue> cues, CharacterSpotlight? spotlight) {

        _cues = cues;
        _spotlight = spotlight;

    }

    /// <summary>
    /// 今の時刻がどれかの区間に入っているかで点け消しする。
    /// </summary>
    /// <param name="from">前の時刻</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        if (_spotlight is null) {

            return;

        }

        bool inside = false;
        foreach (CinematicSpotlightCue cue in _cues) {

            inside |= to >= cue.Start && to < cue.End;

        }

        _spotlight.SetLit(inside);

    }
    /// <summary>
    /// 台本を止めたら明るさを戻す。
    /// </summary>
    internal override void Stop() => _spotlight?.SetLit(false);

}
