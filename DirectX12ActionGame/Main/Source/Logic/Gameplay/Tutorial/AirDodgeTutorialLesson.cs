namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中で回避して移動する練習。回避の向きを決める移動も同時に許可する。
/// </summary>
internal sealed class AirDodgeTutorialLesson : AirTutorialLesson {

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "空中で回避してみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "回避は空中でも使えます";
    /// <summary>
    /// 空中で出す案内を取得する。
    /// </summary>
    protected override string Message => "空中でも回避で移動できます";
    /// <summary>
    /// 空中で待つAction名を取得する。
    /// </summary>
    protected override string Action => "Dodge";
    /// <summary>
    /// 回避の向きを決める移動を同時に許可する。
    /// </summary>
    protected override string[] AllowedWith => ["Move"];

    /// <summary>
    /// 空中で回避したかを返す。
    /// </summary>
    /// <param name="state">練習相手から見たプレイヤーの状態</param>
    /// <returns>回避した場合はtrue</returns>
    protected override bool Performed(PlayerTrainingSnapshot state) => state.Dodge;

}
