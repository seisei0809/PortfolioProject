namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの構図の順番を選ぶ。時間で順に切り替え、今の構図の名前と切替の番号を決める。
/// 結果が出たら結果用の構図へ固定し、開始前の猶予中は基準の構図を使う。入力では切り替えない。
/// </summary>
internal sealed class ClashShotSelector {

    /// <summary>
    /// カメラの設定を保持する。
    /// </summary>
    private readonly BossClashCameraSettings _settings;
    /// <summary>
    /// 結果の構図へ移ったかを保持する。
    /// </summary>
    private bool _resultShot;

    /// <summary>
    /// 構図の順番の設定を受け取る。
    /// </summary>
    /// <param name="settings">カメラの設定</param>
    internal ClashShotSelector(BossClashCameraSettings settings) => _settings = settings;
    /// <summary>
    /// 結果が出たので、結果用の構図へ切り替える。
    /// </summary>
    internal void ShowResult() => _resultShot = true;
    /// <summary>
    /// 今の場面にふさわしい構図の名前と、切替の番号を選ぶ。結果が出ていれば結果用、開始前の猶予中は基準、それ以外は時間で順に切り替える。
    /// </summary>
    /// <param name="time">せめぎあいの開始からの実時間（秒）</param>
    /// <param name="model">押し合いの状態</param>
    /// <returns>構図の名前と切替の番号</returns>
    internal (string Name, int Serial) Choose(float time, ClashModel model) {

        if (_resultShot) {

            return (_settings.ResultShot, int.MaxValue);

        }

        if (model.IntroActive) {

            return (_settings.Sequence[0], 0);

        }

        int serial = (int)(time / _settings.ShotSeconds);
        return (_settings.Sequence[serial % _settings.Sequence.Count], serial);

    }

}
