namespace Seisei3DActionGame.Framework;

/// <summary>
/// 配置済みの操作説明行へ表示するActionと見出しを保持する。
/// </summary>
/// <param name="Name">操作の見出し</param>
/// <param name="Action">刻印を解決する入力Action名</param>
/// <param name="Instruction">刻印の後へ付ける短い操作手順</param>
internal sealed record ControlHelpEntry(string Name, string Action, string Instruction = "") {

    /// <summary>
    /// 操作方法画面とチュートリアルで共用する操作の表示順を保持する。
    /// </summary>
    internal static readonly System.Collections.Immutable.ImmutableList<ControlHelpEntry> Standard = [
        new("移動", "Move"), new("カメラ", "Look"), new("ズームイン・アウト", "Zoom"),
        new("通常攻撃", "Attack"), new("強攻撃", "HeavyAttack"), new("ジャンプ・二段ジャンプ", "Jump"),
        new("回避・空中回避", "Dodge"), new("スキル", "Skill"), new("ロックオン", "LockOn"), new("メニュー", "Settings")
    ];
    /// <summary>
    /// 練習中だけ追加するチャージ操作の説明を保持する。
    /// </summary>
    internal static readonly System.Collections.Immutable.ImmutableList<ControlHelpEntry> Tutorial = Standard.Insert(
        Standard.FindIndex(entry => entry.Action == "HeavyAttack") + 1,
        new("チャージ強攻撃", "HeavyAttack", "を長押しの後離す"));

}
