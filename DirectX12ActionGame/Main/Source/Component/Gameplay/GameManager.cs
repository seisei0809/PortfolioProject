using System.Diagnostics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 旧Sceneで使用する終了入力を管理する。
/// </summary>
[SceneComponent("GameManager")]
public sealed class GameManager : Component {

    /// <summary>
    /// Exit Actionを含むAction Map名を保持する。
    /// </summary>
    [SerializeField]
    private string actionMap = "System";
    /// <summary>
    /// Escapeに割り当てるExit Action名を保持する。
    /// </summary>
    [SerializeField]
    private string exitAction = "Quit";
    /// <summary>
    /// Double Escapeとして扱う最大間隔を保持する。
    /// </summary>
    [SerializeField]
    private float doubleEscapeSeconds = 0.5f;
    /// <summary>
    /// 解決済みの終了入力を保持する。
    /// </summary>
    private InputAction? exit;
    /// <summary>
    /// 前回Escapeを検出したMonotonic Timestampを保持する。
    /// </summary>
    private long _lastEscapeTimestamp;
    /// <summary>
    /// Escapeを1回以上検出済みかを保持する。
    /// </summary>
    private bool _hasPreviousEscape;

    /// <summary>
    /// Exit Actionを解決する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(actionMap, "gameManager.actionMap");
        SettingsValidation.Text(exitAction, "gameManager.exitAction");
        SettingsValidation.Number(doubleEscapeSeconds, "gameManager.doubleEscapeSeconds", 0.0f, inclusiveMinimum: false);

        InputActionMap map = Input.GetActionMap(actionMap);
        exit = map.GetAction(exitAction);

    }
    /// <summary>
    /// Escape 1回でCursorを解放し、短時間の2回押しで旧SceneのGameを終了する。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (exit is null || !exit.WasPressedThisFrame()) {

            return;

        }

        long currentTimestamp = Stopwatch.GetTimestamp();
        if (_hasPreviousEscape && Stopwatch.GetElapsedTime(_lastEscapeTimestamp, currentTimestamp).TotalSeconds <= doubleEscapeSeconds) {

            Context.RequestExit();
            return;

        }

        Core.CursorLocked = false;
        _lastEscapeTimestamp = currentTimestamp;
        _hasPreviousEscape = true;

    }

}
