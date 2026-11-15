using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Application;

/// <summary>
/// メニューで1Frameだけ使用する入力の値。
/// </summary>
/// <param name="Horizontal">左右の移動量</param>
/// <param name="Vertical">上下の移動量</param>
/// <param name="Confirm">決定が押されたか</param>
/// <param name="Cancel">戻る操作が押されたか</param>
/// <param name="Settings">設定の開閉が押されたか</param>
/// <param name="FinishTutorial">練習終了の確認を開く操作（キーボードのキー、またはゲームパッドの左右のトリガーの同時押し）</param>
internal readonly record struct MenuInputFrame(int Horizontal, int Vertical, bool Confirm, bool Cancel, bool Settings,
    bool FinishTutorial = false);

/// <summary>
/// キーボード・ゲームパッドのメニュー操作をまとめ、長押し移動の間隔を制御する。
/// </summary>
internal sealed class MenuInput {

    /// <summary>
    /// 共通のメニュー操作Mapを保持する。
    /// </summary>
    private readonly InputActionMap map;
    /// <summary>
    /// 直前に移動した方向を保持する。
    /// </summary>
    private Vector2 held;
    /// <summary>
    /// 次の長押し移動までの秒数を保持する。
    /// </summary>
    private float repeat;
    /// <summary>
    /// 前のFrameで左右のトリガーを両方押し込んでいたかを保持する。押し込んだ最初のFrameだけを操作として扱う。
    /// </summary>
    private bool triggersHeld;
    /// <summary>
    /// トリガーを押し込んだとみなす値（0から1）。
    /// </summary>
    private const float TriggerPressThreshold = 0.5f;

    /// <summary>
    /// UI操作のMapを解決する。
    /// </summary>
    /// <param name="input">共通の入力サービス</param>
    internal MenuInput(Input input) {

        map = input.GetActionMap("UI");

    }
    /// <summary>
    /// このFrameで画面へ渡す入力を一度だけ作る。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    /// <param name="includeMouse">再CaptureのClickを除外するかの判定</param>
    /// <returns>移動・決定・戻る・設定の操作</returns>
    internal MenuInputFrame Read(float deltaSeconds, bool includeMouse = true) {

        Vector2 value = map.GetAction("Navigate").ReadValue<Vector2>();
        Vector2 direction = new(MathF.Abs(value.X) >= 0.5f ? MathF.Sign(value.X) : 0,
            MathF.Abs(value.Y) >= 0.5f ? -MathF.Sign(value.Y) : 0);
        repeat -= deltaSeconds;
        bool move = direction != Vector2.Zero && (direction != held || repeat <= 0.0f);
        if (move) {

            repeat = direction == held ? 0.1f : 0.35f;

        }
        held = direction;
        // スティックの押し込みは移動中に誤って押しやすいため、練習の終了は左右のトリガーを両方押し込んだ瞬間にする。
        bool triggers = map.GetAction("FinishTutorialLeft").ReadFloat() >= TriggerPressThreshold
            && map.GetAction("FinishTutorialRight").ReadFloat() >= TriggerPressThreshold;
        bool triggersPressed = triggers && !triggersHeld;
        triggersHeld = triggers;
        return new(move ? (int)direction.X : 0, move ? (int)direction.Y : 0,
            map.GetAction("Confirm").WasPressedThisFrame(includeMouse), map.GetAction("Cancel").WasPressedThisFrame(),
            map.GetAction("Settings").WasPressedThisFrame(),
            map.GetAction("FinishTutorial").WasPressedThisFrame() || triggersPressed);

    }

}
