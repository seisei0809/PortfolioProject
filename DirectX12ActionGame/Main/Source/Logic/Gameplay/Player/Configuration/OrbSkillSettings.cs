namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 蒼球のスキル。通常攻撃の命中で溜めた力で、巨大な妖精の玉を持ち上げて投げる。
/// </summary>
public sealed class OrbSkillSettings : SkillSettings {

    /// <summary>
    /// ジャスト回避で加算するGaugeを取得または設定する。
    /// </summary>
    public float JustDodgeGauge { get; set; }
    /// <summary>
    /// 通常攻撃の段の妖精命中で溜まる量を取得または設定する。100で満タン。
    /// </summary>
    public required float GaugePerHit { get; set; }
    /// <summary>
    /// 強攻撃の段が命中した時に溜まる量を取得または設定する。通常の段より多く溜まる。
    /// </summary>
    public required float GaugePerHeavyHit { get; set; }
    /// <summary>
    /// 溜まりの最大値を取得または設定する。この値に達すると蒼球が使える。HUDの%表示はこの値を100%とする。
    /// </summary>
    public required float GaugeMaximum { get; set; }
    /// <summary>
    /// ボタンを押し続けて最大まで溜める秒数を取得または設定する。
    /// </summary>
    public required float ChargeSeconds { get; set; }
    /// <summary>
    /// すぐ離しても玉を持ち上げる最短の秒数を取得または設定する。
    /// </summary>
    public required float MinimumChargeSeconds { get; set; }
    /// <summary>
    /// 投げる動作の秒数を取得または設定する。
    /// </summary>
    public required float ThrowSeconds { get; set; }
    /// <summary>
    /// 投げる動作の開始から玉が手を離れるまでの秒数を取得または設定する。
    /// </summary>
    public required float ReleaseTime { get; set; }
    /// <summary>
    /// 玉の飛ぶ速さ（m/s）を取得または設定する。
    /// </summary>
    public required float FlightSpeed { get; set; }
    /// <summary>
    /// 溜め始めの玉の大きさの倍率を取得または設定する。
    /// </summary>
    public required float MinimumScale { get; set; }
    /// <summary>
    /// 最大の直前まで溜めた玉の大きさの倍率を取得または設定する。溜め始めからここまで線形に大きくなる。
    /// </summary>
    public required float ChargedScale { get; set; }
    /// <summary>
    /// 最大まで溜めた玉の大きさの倍率を取得または設定する。最大に達した瞬間にここまで跳ね上がる。
    /// </summary>
    public required float FullScale { get; set; }
    /// <summary>
    /// 命中時にSuper Armorを無視して怯ませる秒数を取得または設定する。
    /// </summary>
    public required float Stagger { get; set; }
    /// <summary>
    /// 最大まで溜めた玉の命中時に怯ませる秒数を取得または設定する。
    /// </summary>
    public required float FullStagger { get; set; }
    /// <summary>
    /// 玉を持ち上げる非Loop Clip名を取得または設定する。最後の姿勢はボタンを離すまで保持する。
    /// </summary>
    public required string ChargeAnimation { get; set; }
    /// <summary>
    /// 溜めながら歩いている間に再生するLoop Clip名を取得または設定する。空なら歩いていても ChargeAnimation のまま。
    /// </summary>
    public required string ChargeWalkAnimation { get; set; }
    /// <summary>
    /// 玉を投げる非Loop Clip名を取得または設定する。
    /// </summary>
    public required string ThrowAnimation { get; set; }
    /// <summary>
    /// 溜めながら歩く速さの、歩き速度（movement.walkSpeed）に対する倍率を取得または設定する。
    /// </summary>
    public required float ChargeMoveSpeedScale { get; set; }
    /// <summary>
    /// 玉の下端を置く高さ（足元から、m）を取得または設定する。玉の中心は大きさに合わせてこの上へ持ち上がる。
    /// </summary>
    public required float BaseHeight { get; set; }
    /// <summary>
    /// 大きさの倍率1の時の玉の半径（m）を取得または設定する。orb_shellの半径に合わせる。
    /// </summary>
    public required float Radius { get; set; }
    /// <summary>
    /// 命中Effectの拡大に使う、玉の大きさの倍率の効き具合を取得または設定する。1で玉と同じ倍率になる。
    /// </summary>
    public required float ImpactScaleWeight { get; set; }
    /// <summary>
    /// 通常着弾の判定半径を共有するParticleのPathを取得または設定する。
    /// </summary>
    public required string ImpactRadiusEffect { get; set; }
    /// <summary>
    /// 最大着弾の判定半径を共有するParticleのPathを取得または設定する。
    /// </summary>
    public required string FullImpactRadiusEffect { get; set; }
    /// <summary>
    /// 玉が一直線に飛ぶ最大距離（m）を取得または設定する。飛行時間は最大距離 / flightSpeedで決まる。
    /// </summary>
    public required float MaximumDistance { get; set; }
    /// <summary>
    /// 命中時に相手と自分を止めるHit Stop秒数を取得または設定する。
    /// </summary>
    public required float HitStop { get; set; }
    /// <summary>
    /// 命中した瞬間に実行するイベントを取得または設定する。Effectは玉の大きさに合わせて拡大する。
    /// </summary>
    public required List<TimelineEvent> ImpactEvents { get; set; }
    /// <summary>
    /// 最大まで溜まった瞬間に実行するイベントを取得または設定する。
    /// </summary>
    public required List<TimelineEvent> FullChargeEvents { get; set; }
    /// <summary>
    /// 最大まで溜めた玉の命中時に、ImpactEventsへ追加で実行するイベントを取得または設定する。
    /// </summary>
    public required List<TimelineEvent> FullImpactEvents { get; set; }
    /// <summary>
    /// 溜めた割合から玉の大きさの倍率を求める。最大未満は線形、最大では跳ね上がった値になる。
    /// </summary>
    /// <param name = "ratio">最大値に対する現在値の割合</param>
    /// <returns>大きさの倍率</returns>
    public float ScaleAt(float ratio) => ratio >= 1.0f ? FullScale : MinimumScale + (ChargedScale - MinimumScale) * Math.Clamp(ratio,
        0.0f, 1.0f);
    /// <summary>
    /// 型付きの数値とイベントとDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        SettingsValidation.Text(ImpactRadiusEffect, path + ".impactRadiusEffect");
        SettingsValidation.Text(FullImpactRadiusEffect, path + ".fullImpactRadiusEffect");
        SettingsValidation.Finite(GaugePerHit, path + ".gaugePerHit");
        SettingsValidation.Finite(GaugePerHeavyHit, path + ".gaugePerHeavyHit");
        SettingsValidation.Finite(GaugeMaximum, path + ".gaugeMaximum");
        SettingsValidation.Finite(ChargeSeconds, path + ".chargeSeconds");
        SettingsValidation.Finite(MinimumChargeSeconds, path + ".minimumChargeSeconds");
        SettingsValidation.Finite(ThrowSeconds, path + ".throwSeconds");
        SettingsValidation.Finite(ReleaseTime, path + ".releaseTime");
        SettingsValidation.Finite(FlightSpeed, path + ".flightSpeed");
        SettingsValidation.Finite(MinimumScale, path + ".minimumScale");
        SettingsValidation.Finite(ChargedScale, path + ".chargedScale");
        SettingsValidation.Finite(FullScale, path + ".fullScale");
        SettingsValidation.Finite(Stagger, path + ".stagger");
        SettingsValidation.Finite(FullStagger, path + ".fullStagger");
        SettingsValidation.Finite(ChargeMoveSpeedScale, path + ".chargeMoveSpeedScale");
        SettingsValidation.Finite(BaseHeight, path + ".baseHeight");
        SettingsValidation.Finite(Radius, path + ".radius");
        SettingsValidation.Finite(ImpactScaleWeight, path + ".impactScaleWeight");
        SettingsValidation.Finite(MaximumDistance, path + ".maximumDistance");
        SettingsValidation.Finite(HitStop, path + ".hitStop");
        SettingsValidation.Require(JustDodgeGauge >= 0.0f, path + ".justDodgeGauge", "0以上の数値を指定してください。");
        SettingsValidation.Require(DamageFor(OrbDamageKeys.Charged) >= DamageFor(OrbDamageKeys.Minimum),
            path + ".damage", "チャージ時のダメージは最小ダメージ以上にしてください。");
        SettingsValidation.Require(DamageFor(OrbDamageKeys.Full) >= DamageFor(OrbDamageKeys.Charged), path + ".damage",
            "最大チャージ時のダメージはチャージ時のダメージ以上にしてください。");

        SettingsValidation.Require(VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Main), path + ".visualGroups",
            "mainの表示グループを指定してください。");

        SettingsValidation.Require(GaugeMaximum > 0.0f, path + ".gaugeMaximum", "正の数値を指定してください。");
        SettingsValidation.Require(GaugePerHit >= 0.0f, path + ".gaugePerHit", "0以上の数値を指定してください。");
        SettingsValidation.Require(GaugePerHeavyHit >= 0.0f, path + ".gaugePerHeavyHit", "0以上の数値を指定してください。");
        SettingsValidation.Require(ChargeSeconds > 0.0f, path + ".chargeSeconds", "正の数値を指定してください。");
        SettingsValidation.Require(ThrowSeconds > 0.0f, path + ".throwSeconds", "正の数値を指定してください。");
        SettingsValidation.Require(MinimumChargeSeconds >= 0.0f, path + ".minimumChargeSeconds", "0以上の数値を指定してください。");
        SettingsValidation.Require(MinimumChargeSeconds <= ChargeSeconds, path + ".minimumChargeSeconds", "chargeSeconds以下を指定してください。");
        SettingsValidation.Require(MinimumScale > 0.0f, path + ".minimumScale", "正の数値を指定してください。");
        SettingsValidation.Require(ChargedScale >= MinimumScale, path + ".chargedScale", "minimumScale以上を指定してください。");
        SettingsValidation.Require(FullScale >= ChargedScale, path + ".fullScale", "chargedScale以上を指定してください。");
        SettingsValidation.Require(ReleaseTime >= 0.0f, path + ".releaseTime", "0以上の数値を指定してください。");
        SettingsValidation.Require(ReleaseTime <= ThrowSeconds, path + ".releaseTime", "throwSeconds以下を指定してください。");
        SettingsValidation.Require(FlightSpeed > 0.0f, path + ".flightSpeed", "正の数値を指定してください。");
        SettingsValidation.Require(Stagger >= 0.0f, path + ".stagger", "0以上の数値を指定してください。");
        SettingsValidation.Require(FullStagger >= 0.0f, path + ".fullStagger", "0以上の数値を指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(ChargeAnimation), path + ".chargeAnimation", "空でない文字列を指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(ThrowAnimation), path + ".throwAnimation", "空でない文字列を指定してください。");
        SettingsValidation.NotNull(ChargeWalkAnimation, path + ".chargeWalkAnimation", "テキストを指定してください。");
        SettingsValidation.Require(ChargeMoveSpeedScale >= 0.0f, path + ".chargeMoveSpeedScale", "0以上の数値を指定してください。");
        SettingsValidation.Require(Radius > 0.0f, path + ".radius", "正の数値を指定してください。");
        SettingsValidation.Require(ImpactScaleWeight >= 0.0f, path + ".impactScaleWeight", "0以上の数値を指定してください。");
        SettingsValidation.Require(MaximumDistance > 0.0f, path + ".maximumDistance", "正の数値を指定してください。");
        SettingsValidation.Require(HitStop >= 0.0f, path + ".hitStop", "0以上の数値を指定してください。");
        SettingsValidation.NotNull(ImpactEvents, path + ".impactEvents", "一覧を指定してください。");
        SettingsValidation.NotNull(FullChargeEvents, path + ".fullChargeEvents", "一覧を指定してください。");
        SettingsValidation.NotNull(FullImpactEvents, path + ".fullImpactEvents", "一覧を指定してください。");

        ActionTimeline.ValidateEvents(ImpactEvents, null, path);
        damage.ValidateEvents(ImpactEvents, path);
        ActionTimeline.ValidateEvents(FullChargeEvents, null, path);
        damage.ValidateEvents(FullChargeEvents, path);
        ActionTimeline.ValidateEvents(FullImpactEvents, null, path);
        damage.ValidateEvents(FullImpactEvents, path);
        _ = DamageFor(OrbDamageKeys.Minimum);
        _ = DamageFor(OrbDamageKeys.Charged);
        _ = DamageFor(OrbDamageKeys.Full);

    }
    /// <summary>
    /// このスキルが持つイベントの表情参照を検証する。
    /// </summary>
    /// <param name = "face">Morphを合成して表情とまばたきを適用する部品</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public override void ValidateExpressions(FaceSettings face, string path) {

        base.ValidateExpressions(face, path);
        face.ValidateEvents(ImpactEvents, path + ".ImpactEvents");
        face.ValidateEvents(FullChargeEvents, path + ".FullChargeEvents");
        face.ValidateEvents(FullImpactEvents, path + ".FullImpactEvents");
    }

}
