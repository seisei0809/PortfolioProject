using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;

namespace Seisei3DActionGame.Debugging;

/// <summary>
/// Coreが保持するFPSを一定間隔でDebug Consoleへ出力する。
/// </summary>
[SceneComponent("FpsLogger")]
public sealed class FpsLogger : Component {

    /// <summary>
    /// FPSを出力する間隔秒数を保持する。
    /// </summary>
    [SerializeField]
    private float intervalSeconds = 1.0f;

    /// <summary>
    /// 前回のFPS出力からの経過秒数を保持する。
    /// </summary>
    private float _elapsedSeconds;

    /// <summary>
    /// Component開始時に出力間隔を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Number(intervalSeconds, "FpsLogger.IntervalSeconds", 0.0f, inclusiveMinimum: false);

    }
    /// <summary>
    /// Core更新後にFPSの出力間隔を進め、一定間隔で現在値をConsoleへ出力する。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        _elapsedSeconds += deltaSeconds;
        if (_elapsedSeconds < intervalSeconds) {

            return;

        }

        _elapsedSeconds %= intervalSeconds;
        Debug.Log($"FPS: {Core.Fps:F1}");

    }

}
