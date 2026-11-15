using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の時刻に合わせてSceneの時間の速さを変え、終了時に開始前の速さへ戻す。
/// </summary>
internal sealed class CinematicTimeWarpTrack : CinematicTrack {

    /// <summary>
    /// 時間の速さを変えるSceneを保持する。
    /// </summary>
    private readonly Scene _scene;
    /// <summary>
    /// 台本の時間の速さの曲線を保持する。
    /// </summary>
    private readonly CinematicTimeWarp _warp;
    /// <summary>
    /// 開始前のSceneの時間の速さを保持する。
    /// </summary>
    private readonly float _previousTimeScale;

    /// <summary>
    /// 開始前の速さを覚え、台本の最初の速さを掛ける。
    /// </summary>
    /// <param name="scene">時間の速さを変えるScene</param>
    /// <param name="keys">時間の速さの点</param>
    internal CinematicTimeWarpTrack(Scene scene, IReadOnlyList<CinematicSpeedKey> keys) {

        _scene = scene;
        _warp = new CinematicTimeWarp(keys);
        _previousTimeScale = scene.TimeScale;
        scene.TimeScale = _warp.Speed(0.0f);

    }
    /// <summary>
    /// 今の時刻の速さを掛ける。
    /// </summary>
    /// <param name="from">前の時刻</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) => _scene.TimeScale = _warp.Speed(to);
    /// <summary>
    /// 開始前の速さへ戻す。
    /// </summary>
    internal override void Stop() => _scene.TimeScale = _previousTimeScale;

}
