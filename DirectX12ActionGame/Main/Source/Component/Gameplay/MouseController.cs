using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通SceneでCursorの固定・解放とWindow内Clickでの再Captureを管理する。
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
    /// Cursor解放に使う既存のEscape Action名を保持する。
    /// </summary>
    [SerializeField]
    private string releaseAction = "Quit";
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
    /// 解決済みのCursor解放Actionを保持する。
    /// </summary>
    private InputAction? releaseInput;

    /// <summary>
    /// 解決済みのCapture Actionを取得する。Start前に呼ばれたら例外にする。
    /// </summary>
    private InputAction CaptureAction => _captureAction ?? throw new InvalidOperationException("MouseControllerは開始されていません。");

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

        SettingsValidation.Text(releaseAction, "mouseController.releaseAction");
        _captureAction = Input.GetActionMap(actionMap).GetAction(captureAction);
        releaseInput = Input.GetActionMap(actionMap).GetAction(releaseAction);
        if (lockOnStart) {

            Core.CursorLocked = true;

        }

    }
    /// <summary>
    /// EscapeでCursorを解放し、Game画面内のClickで再び固定・非表示にする。
    /// Debug UI表示中はPanel操作を優先して再Captureしない。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        // Escapeは画面の戻る・終了に使わず、他アプリを操作するための解放だけに使う。
        if (releaseInput?.WasPressedThisFrame() == true) {

            Core.CursorLocked = false;
            AllowsGameplayMouse = false;
            return;

        }
        AllowsGameplayMouse = Core.CursorLocked && !Core.DebugUiVisible;
        if (Core.CursorLocked || Core.DebugUiVisible) {

            return;

        }

        InputAction capture = CaptureAction;
        Vector2 position = Input.MousePosition;
        (uint width, uint height) = Core.GetClientSize();
        bool inside = position.X >= 0 && position.X < width && position.Y >= 0 && position.Y < height;
        if (inside && capture.WasPressedThisFrame()) {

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
