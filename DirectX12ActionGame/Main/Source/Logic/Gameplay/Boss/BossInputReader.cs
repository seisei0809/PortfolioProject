using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの入力を読む。カーソルが解放されていれば通常のマウスも受け、表示用の操作機器はゲームパッドの接続で決める。
/// </summary>
internal sealed class BossInputReader {

    /// <summary>
    /// 通常攻撃のActionを保持する。
    /// </summary>
    private readonly InputAction _attack;
    /// <summary>
    /// 強攻撃のActionを保持する。
    /// </summary>
    private readonly InputAction _heavy;
    /// <summary>
    /// カーソルとデバッグ表示の状態を読むCoreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// ゲームパッドの状態を読む入力を保持する。
    /// </summary>
    private readonly Input _input;

    /// <summary>
    /// 2つのActionと入力の窓口を受け取る。
    /// </summary>
    /// <param name="attack">通常攻撃のAction</param>
    /// <param name="heavy">強攻撃のAction</param>
    /// <param name="core">カーソルとデバッグ表示の状態を読むCore</param>
    /// <param name="input">ゲームパッドの状態を読む入力</param>
    internal BossInputReader(InputAction attack, InputAction heavy, CoreRuntime core, Input input) {

        _attack = attack;
        _heavy = heavy;
        _core = core;
        _input = input;

    }
    /// <summary>
    /// このFrameに押されたせめぎあいのボタンを読む。
    /// </summary>
    /// <returns>通常攻撃ボタンと強攻撃ボタンの押下、ゲームパッドの接続</returns>
    internal ClashInput Read() {

        bool includeMouse = _core.CursorLocked && !_core.DebugUiVisible;
        bool attack = _attack.WasPressedThisFrame(includeMouse);
        bool heavy = _heavy.WasPressedThisFrame(includeMouse);
        GamepadState pad = _input.GetGamepadState(0);
        // 入力の履歴ではなく接続中の機器で表示を選び、無操作やマウスの動きで表記を戻さない。
        return new ClashInput(attack, heavy, _input.UsesGamepad);

    }

}
