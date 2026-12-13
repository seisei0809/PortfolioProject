using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の時間の速さを決める1つの点。点の間は直線で変化し、1より小さいとSceneの時間が遅くなる（スローモーション）。
/// </summary>
public sealed class CinematicSpeedKey : IValidatable {

    /// <summary>
    /// 演出の開始からの秒数（演出の時計）を取得する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// この時刻の時間の速さ（1で通常）を取得する。
    /// </summary>
    public float Speed { get; set; } = 1.0f;

    /// <summary>
    /// 時刻と速さが有効な値かを検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time");
        // 0.01まで下げられる（一閃の時間停止）。0にすると台本の時計も止まって先へ進まないので許さない。
        SettingsValidation.Number(Speed, path + ".speed", 0.01f, 4.0f);

    }

}
