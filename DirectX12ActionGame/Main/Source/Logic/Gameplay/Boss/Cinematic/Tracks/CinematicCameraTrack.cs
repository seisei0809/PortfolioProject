namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本のショットで撮るカメラを、ボスのカメラの制御へ渡し、台本の時刻を進め、終了時に制御を返す。
/// </summary>
internal sealed class CinematicCameraTrack : CinematicTrack {

    /// <summary>
    /// 指定時刻の状態を再現する対象であることを示す。
    /// </summary>
    internal override bool RestoresStateAtTime => true;

    /// <summary>
    /// 制御を渡したカメラの操作部を保持する。
    /// </summary>
    private readonly PlayerCameraRig _rig;

    /// <summary>
    /// 撮影しているカメラを取得する。
    /// </summary>
    internal CinematicShotCamera Camera { get; }

    /// <summary>
    /// ショットのカメラを作り、カメラの制御を渡す。
    /// </summary>
    /// <param name="stage">演出の座標系</param>
    /// <param name="shots">ショットの並び</param>
    /// <param name="rig">制御を渡すカメラの操作部</param>
    internal CinematicCameraTrack(BossCinematicStage stage, IReadOnlyList<CinematicShot> shots, PlayerCameraRig rig) {

        _rig = rig;
        Camera = new CinematicShotCamera(shots, () => (stage.Player.Position, stage.Player.Forward),
            () => (stage.Boss.Position, stage.Boss.Forward), stage.CameraAnchor, stage.CameraBone);
        rig.SetDirector(Camera);

    }
    /// <summary>
    /// カメラの時刻を今の時刻にする。
    /// </summary>
    /// <param name="from">前の時刻</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) => Camera.Time = to;
    /// <summary>
    /// カメラの制御を返す。
    /// </summary>
    internal override void Stop() => _rig.ReleaseDirector(Camera);

}
