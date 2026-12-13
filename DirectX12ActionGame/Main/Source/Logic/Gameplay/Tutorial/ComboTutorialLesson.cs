namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実際のコンボ受付窓で時間を止め、通常・強・通常をつなぐ練習を担当する。
/// </summary>
internal sealed class ComboTutorialLesson : TutorialLesson {

    /// <summary>
    /// 練習する操作を順に保持する。
    /// </summary>
    private readonly string[] actions = ["Attack", "HeavyAttack", "Attack"];
    /// <summary>
    /// 次に開始を確認する攻撃の番号を保持する。
    /// </summary>
    private int index;
    /// <summary>
    /// 入力前の攻撃開始通し番号を保持する。
    /// </summary>
    private int serial;
    /// <summary>
    /// 現在の攻撃が実際に始まったかを保持する。
    /// </summary>
    private bool observed;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title => "攻撃をつなげてみよう";
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation => "通常攻撃と強攻撃はつなげられます\n攻撃の途中で次のボタンを押すとつながります";
    /// <summary>
    /// 最初の通常攻撃を待つ。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) {

        serial = session.Snapshot.AttackSerial;
        session.Prompt("まず通常攻撃を出そう", actions[0]);

    }
    /// <summary>
    /// 攻撃開始番号の変化と実際の取消窓を確認し、次の操作を示す。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        PlayerTrainingSnapshot state = session.Snapshot;
        if (!observed && state.AttackSerial > serial) {

            observed = true;
            serial = state.AttackSerial;
            session.Allow();

        }
        if (observed && index < actions.Length - 1 && state.CanChain) {

            ++index;
            observed = false;
            session.Prompt(index == 1 ? "攻撃の途中で強攻撃を押すとつながります" : "続けて通常攻撃へつなげよう", actions[index]);

        }
        Complete = index == actions.Length - 1 && observed && state.Grounded && state.Idle;

    }

}
