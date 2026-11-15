namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 状態自身が返す練習用の行動分類。入力やクラス名ではなく開始済みの行動を表す。
/// </summary>
/// <param name="Locomotion">地上で待機または移動しているか</param>
/// <param name="NormalAttack">通常攻撃中か</param>
/// <param name="HeavyAttack">強攻撃中か</param>
/// <param name="Dodge">通常の回避中か</param>
/// <param name="ComboAttack">コンボの取消窓を持つ攻撃中か</param>
internal readonly record struct PlayerTrainingTraits(bool Locomotion = false, bool NormalAttack = false,
    bool HeavyAttack = false, bool Dodge = false, bool ComboAttack = false);
