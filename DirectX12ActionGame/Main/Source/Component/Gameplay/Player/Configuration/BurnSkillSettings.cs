namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紅炎のスキル。妖精の攻撃の段の命中で敵に炎を宿し、スキルでまとめて爆発させる。
/// </summary>
public sealed class BurnSkillSettings : SkillSettings {

    /// <summary>
    /// HUDに表示する印の名称を取得または設定する。
    /// </summary>
    public string MarkLabel { get; set; } = string.Empty;
    /// <summary>
    /// 印の表示に使用するVisualGroupsの役割名を取得または設定する。
    /// </summary>
    public string MarkVisualRole { get; set; } = string.Empty;
    /// <summary>
    /// ジャスト回避で宿す炎の数を取得または設定する。
    /// </summary>
    public int JustDodgeStacks { get; set; }
    /// <summary>
    /// 炎の爆発を指示する非Loop Clip名を取得または設定する。
    /// </summary>
    public string Animation { get; set; } = "BurnSnap";
    /// <summary>
    /// 合図の動作を再生する秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; } = 0.4f;
    /// <summary>
    /// 合図の開始から炎を爆発させるまでの秒数を取得または設定する。
    /// </summary>
    public float ReleaseTime { get; set; } = 0.2f;
    /// <summary>
    /// 1体の敵に宿せる炎の最大数を取得または設定する。
    /// </summary>
    public int MaxStacks { get; set; } = 8;
    /// <summary>
    /// 通常攻撃の段の妖精命中で宿る数を取得または設定する。
    /// </summary>
    public int StacksPerHit { get; set; } = 1;
    /// <summary>
    /// 強攻撃の段が命中した時に宿る数を取得または設定する。
    /// </summary>
    public int StacksPerHeavyHit { get; set; } = 1;
    /// <summary>
    /// 最大数で爆発させた時にSuper Armorを無視して怯ませる秒数を取得または設定する。
    /// </summary>
    public float FullStagger { get; set; } = 1.0f;
    /// <summary>
    /// 敵に宿った炎が回る半径（m）を取得または設定する。
    /// </summary>
    public float OrbitRadius { get; set; } = 0.8f;
    /// <summary>
    /// 敵に宿った炎が回る角速度（ラジアン/秒）を取得または設定する。
    /// </summary>
    public float OrbitSpeed { get; set; } = 2.0f;
    /// <summary>
    /// 敵に宿った炎が回りながら上下する振れ幅（m）を取得または設定する。
    /// </summary>
    public float OrbitVerticalAmplitude { get; set; } = 0.3f;
    /// <summary>
    /// 爆発で相手と自分を止めるHit Stop秒数を取得または設定する。
    /// </summary>
    public float HitStop { get; set; } = 0.05f;
    /// <summary>
    /// 爆発の瞬間に実行するイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> ExplodeEvents { get; set; } = [];

    /// <summary>
    /// 型付きの数値・参照・イベントと必要なDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        if (JustDodgeStacks < 0 || JustDodgeStacks > MaxStacks) {

            throw new InvalidDataException($"Invalid burn bonus: {path}");

        }

        if (string.IsNullOrWhiteSpace(MarkLabel) || string.IsNullOrWhiteSpace(MarkVisualRole) || !VisualGroups.ContainsKey(MarkVisualRole)) {

            throw new InvalidDataException($"Missing visual group: {path}");

        }

        if (MaxStacks <= 0 || StacksPerHit <= 0 || StacksPerHeavyHit <= 0 || !(FullStagger >= 0.0f) || !(OrbitRadius >= 0.0f) || !float.IsFinite(OrbitSpeed) || !(OrbitVerticalAmplitude >= 0.0f) || !(HitStop >= 0.0f) || ExplodeEvents is null || string.IsNullOrWhiteSpace(Animation) || !float.IsFinite(Duration) || Duration <= 0.0f || !float.IsFinite(ReleaseTime) || ReleaseTime < 0.0f || ReleaseTime > Duration) {

            throw new InvalidDataException($"Invalid Burn skill: {path}");

        }

        ActionTimeline.ValidateEvents(ExplodeEvents, null, path);
        damage.ValidateEvents(ExplodeEvents, path);
        _ = damage.Skill(Id, BurnDamageKeys.PerStack);

    }

}
