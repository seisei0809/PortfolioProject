namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習の成否を、キー入力ではなく実際に開始された行動から読む。
/// </summary>
/// <param name="Ready">描画とRuntimeが準備済みか</param>
/// <param name="Idle">地上の移動状態か</param>
/// <param name="Grounded">接地しているか</param>
/// <param name="Attack">通常攻撃中か</param>
/// <param name="Heavy">強攻撃中か</param>
/// <param name="Dodge">回避中か</param>
/// <param name="JumpCount">今回のジャンプ段数</param>
/// <param name="AttackSerial">開始した攻撃の通し番号</param>
/// <param name="CanChain">次の攻撃をつなげられる時間窓か</param>
internal readonly record struct PlayerTrainingSnapshot(bool Ready, bool Idle, bool Grounded, bool Attack, bool Heavy,
    bool Dodge, int JumpCount, int AttackSerial, bool CanChain);
