using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerが読むInput Action Mapの名前と先行入力の秒数。
/// </summary>
public sealed class PlayerInputSettings : IValidatable {

    /// <summary>
    /// Action Map名を取得または設定する。
    /// </summary>
    public string ActionMap { get; set; } = "Player";
    /// <summary>
    /// 移動Action名を取得または設定する。
    /// </summary>
    public string Move { get; set; } = "Move";
    /// <summary>
    /// 攻撃Action名を取得または設定する。
    /// </summary>
    public string Attack { get; set; } = "Attack";
    /// <summary>
    /// 強攻撃Action名を取得または設定する。
    /// </summary>
    public string HeavyAttack { get; set; } = "HeavyAttack";
    /// <summary>
    /// ジャンプAction名を取得または設定する。
    /// </summary>
    public string Jump { get; set; } = "Jump";
    /// <summary>
    /// 回避Action名を取得または設定する。
    /// </summary>
    public string Dodge { get; set; } = "Dodge";
    /// <summary>
    /// Lock-on切り替えAction名を取得または設定する。
    /// </summary>
    public string LockOn { get; set; } = "LockOn";
    /// <summary>
    /// 現在の属性のスキルを使うAction名を取得または設定する。
    /// </summary>
    public string Skill { get; set; } = "Skill";
    /// <summary>
    /// 攻撃・強攻撃・回避・ジャンプ・スキルの押下を覚えておく秒数を取得または設定する。5種類の先行入力に共通で使う。
    /// </summary>
    public float BufferSeconds { get; set; } = 0.25f;
    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Text(ActionMap, path + ".actionMap");
        Text(Move, path + ".move");
        Text(Attack, path + ".attack");
        Text(HeavyAttack, path + ".heavyAttack");
        Text(Jump, path + ".jump");
        Text(Dodge, path + ".dodge");
        Text(Skill, path + ".skill");
        Text(LockOn, path + ".lockOn");
        Number(value: BufferSeconds, path: path + ".bufferSeconds");

    }

}
