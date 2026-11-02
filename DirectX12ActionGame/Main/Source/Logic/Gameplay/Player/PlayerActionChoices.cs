namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 行動中に受け付ける先行入力の種類と優先順を、Stateごとに指定する値。
/// </summary>
internal readonly record struct PlayerActionChoices {

    /// <summary>
    /// ジャンプを許可するかを取得する。
    /// </summary>
    internal required bool Jump { get; init; }
    /// <summary>
    /// 回避を許可するかを取得する。取消窓がある時は窓の判定も通る必要がある。
    /// </summary>
    internal required bool Dodge { get; init; }
    /// <summary>
    /// スキルを許可するかを取得する。
    /// </summary>
    internal required bool Skill { get; init; }
    /// <summary>
    /// 通常攻撃の先行入力を許可するかを取得する。取消窓がある時は窓の判定も通る必要がある。
    /// </summary>
    internal required bool Attack { get; init; }
    /// <summary>
    /// 回避をジャンプより先に判定するかを取得する。
    /// </summary>
    internal required bool DodgeFirst { get; init; }
    /// <summary>
    /// 回避と攻撃の取消窓を判定するTimelineの再生口を取得する。取消窓を使わない行動はnull。
    /// </summary>
    internal ActionTimelinePlayer? CancelWindow { get; init; }

    /// <summary>
    /// 取消窓を通ったうえで回避を許可するかを取得する。
    /// </summary>
    internal bool AllowsDodge => Dodge && (CancelWindow?.CanCancelInto(PlayerKeys.Cancel.Dodge) ?? true);
    /// <summary>
    /// 取消窓を通ったうえで通常攻撃を許可するかを取得する。
    /// </summary>
    internal bool AllowsAttack => Attack && (CancelWindow?.CanCancelInto(PlayerKeys.Cancel.Attack) ?? true);

    /// <summary>
    /// 地上移動と空中で使う、ジャンプ・回避・スキル・攻撃の全種類を優先順 ジャンプ→回避→スキル→攻撃で許可する。
    /// </summary>
    internal static PlayerActionChoices Standard => new() { Jump = true, Dodge = true, Skill = true, Attack = true, DodgeFirst = false };
    /// <summary>
    /// 乗る行動で使う。回避→ジャンプ→攻撃の順で許可し、スキルは降りる処理で扱う。
    /// </summary>
    internal static PlayerActionChoices Ride => new() { Jump = true, Dodge = true, Skill = false, Attack = true, DodgeFirst = true };
    /// <summary>
    /// Timelineの取消窓で使う。ジャンプは許可せず、回避→スキル→攻撃の順で判定する。
    /// </summary>
    /// <param name = "window">取消窓を判定するTimelineの再生口</param>
    /// <param name = "allowsSkill">この行動がスキルへの取消を許可するか</param>
    /// <returns>取消窓用の許可内容</returns>
    internal static PlayerActionChoices Timeline(ActionTimelinePlayer window, bool allowsSkill) => new() { Jump = false,
        Dodge = true, Skill = allowsSkill, Attack = true, DodgeFirst = true, CancelWindow = window };
    /// <summary>
    /// 回避だけを許可する。窓を指定した時は取消窓を通った時だけ回避する。
    /// </summary>
    /// <param name = "window">取消窓を判定するTimelineの再生口。窓を使わない行動はnull</param>
    /// <returns>回避だけの許可内容</returns>
    internal static PlayerActionChoices DodgeOnly(ActionTimelinePlayer? window) => new() { Jump = false, Dodge = true,
        Skill = false, Attack = false, DodgeFirst = true, CancelWindow = window };

}
