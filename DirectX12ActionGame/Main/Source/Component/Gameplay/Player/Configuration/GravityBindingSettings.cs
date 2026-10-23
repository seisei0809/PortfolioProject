using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避で展開する重力拘束の時間と範囲を保持する。
/// </summary>
public sealed class GravityBindingSettings : IValidatable {

    /// <summary>
    /// 位置拘束デバフの表示定義を取得または設定する。
    /// </summary>
    public required DebuffDefinition Debuff { get; set; }
    /// <summary>
    /// 実時間での持続秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// 敵を捕らえる水平半径を取得または設定する。
    /// </summary>
    public float Radius { get; set; }
    /// <summary>
    /// 足元から円柱上端までの判定高さを取得または設定する。
    /// </summary>
    public float CollisionHeight { get; set; }
    /// <summary>
    /// 継続ダメージの実時間間隔を取得または設定する。
    /// </summary>
    public float TickSeconds { get; set; }
    /// <summary>
    /// 床から描画を浮かせる高さを取得または設定する。
    /// </summary>
    public float VisualHeight { get; set; }
    /// <summary>
    /// 圧力が降り始める床からの高さを取得または設定する。
    /// </summary>
    public float PressureHeight { get; set; }
    /// <summary>
    /// 初回だけ上空から床へ押し下げる秒数を取得または設定する。
    /// </summary>
    public float PressureSettleSeconds { get; set; }
    /// <summary>
    /// 半径方向へ分散する圧力の層数を取得または設定する。
    /// </summary>
    public int PressureLayers { get; set; }
    /// <summary>
    /// 同期した圧力面の厚さを取得または設定する。
    /// </summary>
    public float PressureThickness { get; set; }
    /// <summary>
    /// 押し込みが床に到達した瞬間の演出イベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> PressEvents { get; set; } = [];
    /// <summary>
    /// 必須の有限値と持続時間内の周期を検証する。
    /// </summary>
    /// <param name="path">設定のJSON Path</param>
    public void Validate(string path) {

        SettingsValidation.Part(Debuff, path + ".debuff");
        SettingsValidation.Number(Duration, path + ".duration", inclusiveMinimum: false);
        SettingsValidation.Number(Radius, path + ".radius", inclusiveMinimum: false);
        SettingsValidation.Number(CollisionHeight, path + ".collisionHeight", inclusiveMinimum: false);
        SettingsValidation.Number(TickSeconds, path + ".tickSeconds", maximum: Duration, inclusiveMinimum: false);
        SettingsValidation.Number(VisualHeight, path + ".visualHeight");
        SettingsValidation.Number(PressureHeight, path + ".pressureHeight", inclusiveMinimum: false);
        SettingsValidation.Number(PressureSettleSeconds, path + ".pressureSettleSeconds", maximum: Duration, inclusiveMinimum: false);
        SettingsValidation.Require(PressureLayers >= 2, path + ".pressureLayers", "at least two pressure layers required");
        SettingsValidation.Number(PressureThickness, path + ".pressureThickness", maximum: PressureHeight, inclusiveMinimum: false);
        SettingsValidation.NotNull(PressEvents, path + ".pressEvents", "event list required");
        ActionTimeline.ValidateEvents(PressEvents, null, path + ".pressEvents");

    }

}
