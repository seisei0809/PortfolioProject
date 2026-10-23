using System.Diagnostics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Game全体の終了入力と、実行中のFullscreen切替を管理する。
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
    /// Fullscreenを切り替えるAction名を保持する。
    /// </summary>
    [SerializeField]
    private string fullscreenAction = "ToggleFullscreen";

    /// <summary>
    /// 解決済みのExit ActionとFullscreen切替Actionを保持する。
    /// </summary>
    private GameManagerBound? _bound;
    /// <summary>
    /// 解決済みの操作を取得する。Start前に呼ばれたら例外にする。
    /// </summary>
    private GameManagerBound Bound => _bound ?? throw new InvalidOperationException("GameManager has not started.");
    /// <summary>
    /// 解決済みのExit ActionとFullscreen切替Actionの組。
    /// </summary>
    private sealed record GameManagerBound(InputAction Fullscreen, InputAction Exit);
    /// <summary>
    /// 前回Escapeを検出したMonotonic Timestampを保持する。
    /// </summary>
    private long _lastEscapeTimestamp;
    /// <summary>
    /// Escapeを1回以上検出済みかを保持する。
    /// </summary>
    private bool _hasPreviousEscape;

    /// <summary>
    /// Exit ActionとFullscreen切替Actionを解決する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(actionMap, "gameManager.actionMap");
        SettingsValidation.Text(exitAction, "gameManager.exitAction");
        SettingsValidation.Text(fullscreenAction, "gameManager.fullscreenAction");
        SettingsValidation.Number(doubleEscapeSeconds, "gameManager.doubleEscapeSeconds", 0.0f, inclusiveMinimum: false);

        InputActionMap map = Input.GetActionMap(actionMap);
        InputAction exit = map.GetAction(exitAction);
        InputAction fullscreen = map.GetAction(fullscreenAction);
        _bound = new GameManagerBound(fullscreen, exit);

    }
    /// <summary>
    /// F11でFullscreenを切り替え、Escape 1回でCursorを解放し、短時間の2回押しでGameを終了する。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        // Fullscreen切替はCoreがSwapChainのSizeまで合わせるため、押した瞬間に反転させるだけでよい。
        GameManagerBound bound = Bound;
        InputAction fullscreen = bound.Fullscreen;
        if (fullscreen.WasPressedThisFrame()) {

            Core.SetFullscreen(!Core.IsFullscreen);

        }

        InputAction exit = bound.Exit;
        if (!exit.WasPressedThisFrame()) {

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
