namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中でもう一度跳ぶ二段ジャンプを練習する。
/// </summary>
internal sealed class DoubleJumpTutorialLesson : AirTutorialLesson {

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "二段ジャンプしてみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "ジャンプ中にもう一度押すと\n空中でもう一段ジャンプできます";
    /// <summary>
    /// 空中で出す案内を取得する。
    /// </summary>
    protected override string Message => "空中でもう一度押すと二段ジャンプできます";
    /// <summary>
    /// 空中で待つAction名を取得する。
    /// </summary>
    protected override string Action => "Jump";

    /// <summary>
    /// 二回目のジャンプを出せたかを返す。
    /// </summary>
    /// <param name="state">練習相手から見たプレイヤーの状態</param>
    /// <returns>二段ジャンプした場合はtrue</returns>
    protected override bool Performed(PlayerTrainingSnapshot state) => state.JumpCount >= 2;

}
