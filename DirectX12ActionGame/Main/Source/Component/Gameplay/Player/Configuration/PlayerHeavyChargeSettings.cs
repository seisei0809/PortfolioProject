using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強攻撃の溜め。ボタンを押し続けて満タンまで溜めて離すと、Damage・Effect・怯みが大きい強攻撃になる。
/// 満タン前に離した時は、通常の強攻撃と同じ。
/// </summary>
public sealed class PlayerHeavyChargeSettings : IValidatable {

    /// <summary>
    /// 押し始めから満タンになるまでの秒数を取得または設定する。
    /// </summary>
    public float FullSeconds { get; set; }
    /// <summary>
    /// 強攻撃のTimelineがこの秒に達したら、構えの姿勢のまま溜めに入る秒数を取得または設定する。
    /// 最初のFairyイベントより前の秒にする。
    /// </summary>
    public float HoldTime { get; set; }
    /// <summary>
    /// 満タンで離した強攻撃のDamageへ掛ける倍率を取得または設定する。
    /// </summary>
    public float DamageMultiplier { get; set; }
    /// <summary>
    /// 満タンで離した強攻撃のEffectへ掛ける大きさの倍率を取得または設定する。
    /// </summary>
    public float EffectScale { get; set; }
    /// <summary>
    /// 満タンで離した強攻撃の妖精の薙ぎ半径と爪の間隔へ掛ける見た目の倍率を取得または設定する。
    /// </summary>
    public float SweepScale { get; set; } = 1.0f;
    /// <summary>
    /// 満タンで離した強攻撃のHit Stopへ掛ける倍率を取得または設定する。
    /// </summary>
    public float HitStopMultiplier { get; set; }
    /// <summary>
    /// 満タンで離した強攻撃の怯み秒数へ掛ける倍率を取得または設定する。
    /// </summary>
    public float StaggerMultiplier { get; set; }
    /// <summary>
    /// 満タンで離した強攻撃が相手のBreakゲージを溜める倍率を取得または設定する。
    /// </summary>
    public float BreakMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 満タンになった瞬間にPlayerの位置で再生する、属性共通の火花のEffect Pathを取得または設定する。
    /// </summary>
    public string FullSparkEffect { get; set; } = string.Empty;
    /// <summary>
    /// 満タンになった瞬間に実行するCameraなどのイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> FullEvents { get; set; } = [];
    /// <summary>
    /// 満タンで離した瞬間に実行する衝撃波・火花・Cameraイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> ReleaseEvents { get; set; } = [];

    /// <summary>
    /// 満タンで離した強攻撃に掛けるDamage・Hit Stop・怯み・Breakの倍率を取得する。
    /// </summary>
    internal ImpactScale Impact => new(DamageMultiplier, HitStopMultiplier, StaggerMultiplier, BreakMultiplier);

    /// <summary>
    /// 必須項目と数値の範囲を検証する。
    /// </summary>
    /// <param name = "path">エラー表示用Profile Path</param>
    public void Validate(string path) {

        // 溜めの各倍率は独立に検証し、イベントは共通の登録表で照合する。
        SettingsValidation.Number(value: FullSeconds, path: path + ".fullSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: HoldTime, path: path + ".holdTime");
        SettingsValidation.Number(value: DamageMultiplier, path: path + ".damageMultiplier", inclusiveMinimum: false);
        SettingsValidation.Number(value: EffectScale, path: path + ".effectScale", inclusiveMinimum: false);
        SettingsValidation.Number(value: SweepScale, path: path + ".sweepScale", inclusiveMinimum: false);
        SettingsValidation.Number(value: HitStopMultiplier, path: path + ".hitStopMultiplier", inclusiveMinimum: false);
        SettingsValidation.Number(value: StaggerMultiplier, path: path + ".staggerMultiplier", inclusiveMinimum: false);
        SettingsValidation.Number(value: BreakMultiplier, path: path + ".breakMultiplier", inclusiveMinimum: false);
        SettingsValidation.Text(FullSparkEffect, path + ".fullSparkEffect");
        SettingsValidation.NotNull(FullEvents, path + ".fullEvents", "event list required");
        SettingsValidation.NotNull(ReleaseEvents, path + ".releaseEvents", "event list required");
        ActionTimeline.ValidateEvents(FullEvents, null, path + ".fullEvents");
        ActionTimeline.ValidateEvents(ReleaseEvents, null, path + ".releaseEvents");

    }

}
