using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の調整値。
/// </summary>
public sealed class PlayerFairySettings : IValidatable {

    /// <summary>
    /// 妖精が届く水平距離（m）を取得または設定する。Lock-on中でもこれより遠い相手には届かない。Timelineのイベントが個別の距離を持てばそちらを使う。
    /// </summary>
    public float Reach { get; set; } = 8.0f;
    /// <summary>
    /// 狙う相手がいない時に、Playerの正面へ飛ばす距離（m）を取得または設定する。空振りでも動きが見えるようにする。
    /// </summary>
    public float MissDistance { get; set; } = FairyAttackService.DefaultMissDistance;
    /// <summary>
    /// ジャスト回避の瞬間に、攻撃してきた相手へ向けて実行するイベントの一覧を取得または設定する。属性ごとの効果はSkillsに書く。
    /// </summary>
    public List<TimelineEvent> JustDodge { get; set; } = [];
    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Number(value: Reach, path: path + ".reach", inclusiveMinimum: false);
        Number(value: MissDistance, path: path + ".missDistance");
        NotNull(JustDodge, path + ".justDodge", "event list required");
        ActionTimeline.ValidateEvents(JustDodge, null, path + ".justDodge");

    }

}
