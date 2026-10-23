using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Gameplay中のCursor固定・非表示と再Captureを管理する。
/// </summary>
[SceneComponent("MouseController")]
public sealed class MouseController : Component {

    /// <summary>
    /// Capture Actionを含むAction Map名を保持する。
    /// </summary>
    [SerializeField]
    private string actionMap = "System";
    /// <summary>
    /// Cursor再Captureに使うAction名を保持する。
    /// </summary>
    [SerializeField]
    private string captureAction = "CaptureMouse";
    /// <summary>
    /// Start時にCursorを固定するかを保持する。
    /// </summary>
    [SerializeField]
    private bool lockOnStart = true;

    /// <summary>
    /// 解決済みCapture Actionを保持する。
    /// </summary>
    private InputAction? _captureAction;

    /// <summary>
    /// 解決済みのCapture Actionを取得する。Start前に呼ばれたら例外にする。
    /// </summary>
    private InputAction CaptureAction => _captureAction ?? throw new InvalidOperationException("MouseController has not started.");

    /// <summary>
    /// このFrameのMouse入力を戦闘へ渡せるかを取得する。再CaptureするFrameもfalseを保つ。
    /// </summary>
    internal bool AllowsGameplayMouse { get; private set; }

    /// <summary>
    /// Capture Actionを解決し、必要ならCursorを固定する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(actionMap, "mouseController.actionMap");
        SettingsValidation.Text(captureAction, "mouseController.captureAction");

        _captureAction = Input.GetActionMap(actionMap).GetAction(captureAction);
        if (lockOnStart) {

            Core.CursorLocked = true;

        }

    }
    /// <summary>
    /// Cursor解放中のGame画面Clickで再び固定・非表示にする。
    /// Debug UI表示中はPanel操作を優先して再Captureしない。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        AllowsGameplayMouse = Core.CursorLocked && !Core.DebugUiVisible;
        if (Core.CursorLocked || Core.DebugUiVisible) {

            return;

        }

        InputAction capture = CaptureAction;
        if (capture.WasPressedThisFrame()) {

            Core.CursorLocked = true;

        }

    }
    /// <summary>
    /// Component破棄時はCursorを必ず解放する。
    /// </summary>
    public override void OnDestroy() {

        Core.CursorLocked = false;

    }

}
