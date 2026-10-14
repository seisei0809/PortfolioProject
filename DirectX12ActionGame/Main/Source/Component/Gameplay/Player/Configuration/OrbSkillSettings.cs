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
    public float GaugePerHit { get; set; } = 25.0f;
    /// <summary>
    /// 強攻撃の段が命中した時に溜まる量を取得または設定する。通常の段より多く溜まる。
    /// </summary>
    public float GaugePerHeavyHit { get; set; } = 25.0f;
    /// <summary>
    /// 溜まりの最大値を取得または設定する。この値に達すると蒼球が使える。HUDの%表示はこの値を100%とする。
    /// </summary>
    public float GaugeMaximum { get; set; } = 100.0f;
    /// <summary>
    /// ボタンを押し続けて最大まで溜める秒数を取得または設定する。
    /// </summary>
    public float ChargeSeconds { get; set; } = 2.0f;
    /// <summary>
    /// すぐ離しても玉を持ち上げる最短の秒数を取得または設定する。
    /// </summary>
    public float MinimumChargeSeconds { get; set; } = 0.3f;
    /// <summary>
    /// 投げる動作の秒数を取得または設定する。
    /// </summary>
    public float ThrowSeconds { get; set; } = 0.5f;
    /// <summary>
    /// 投げる動作の開始から玉が手を離れるまでの秒数を取得または設定する。
    /// </summary>
    public float ReleaseTime { get; set; } = 0.15f;
    /// <summary>
    /// 玉の飛ぶ速さ（m/s）を取得または設定する。
    /// </summary>
    public float FlightSpeed { get; set; } = 14.0f;
    /// <summary>
    /// 溜め始めの玉の大きさの倍率を取得または設定する。
    /// </summary>
    public float MinimumScale { get; set; } = 0.5f;
    /// <summary>
    /// 最大の直前まで溜めた玉の大きさの倍率を取得または設定する。溜め始めからここまで線形に大きくなる。
    /// </summary>
    public float ChargedScale { get; set; } = 1.3f;
    /// <summary>
    /// 最大まで溜めた玉の大きさの倍率を取得または設定する。最大に達した瞬間にここまで跳ね上がる。
    /// </summary>
    public float FullScale { get; set; } = 1.9f;
    /// <summary>
    /// 命中時にSuper Armorを無視して怯ませる秒数を取得または設定する。
    /// </summary>
    public float Stagger { get; set; } = 1.5f;
    /// <summary>
    /// 最大まで溜めた玉の命中時に怯ませる秒数を取得または設定する。
    /// </summary>
    public float FullStagger { get; set; } = 3.0f;
    /// <summary>
    /// 玉を持ち上げる非Loop Clip名を取得または設定する。最後の姿勢はボタンを離すまで保持する。
    /// </summary>
    public string ChargeAnimation { get; set; } = "OrbCharge";
    /// <summary>
    /// 溜めながら歩いている間に再生するLoop Clip名を取得または設定する。空なら歩いていても ChargeAnimation のまま。
    /// </summary>
    public string ChargeWalkAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 玉を投げる非Loop Clip名を取得または設定する。
    /// </summary>
    public string ThrowAnimation { get; set; } = "OrbThrow";
    /// <summary>
    /// 溜めながら歩く速さの、歩き速度（movement.walkSpeed）に対する倍率を取得または設定する。
    /// </summary>
    public float ChargeMoveSpeedScale { get; set; } = 1.0f;
    /// <summary>
    /// 玉の下端を置く高さ（足元から、m）を取得または設定する。玉の中心は大きさに合わせてこの上へ持ち上がる。
    /// </summary>
    public float BaseHeight { get; set; } = 1.3f;
    /// <summary>
    /// 大きさの倍率1の時の玉の半径（m）を取得または設定する。orb_shellの半径に合わせる。
    /// </summary>
    public float Radius { get; set; } = 0.9f;
    /// <summary>
    /// 命中Effectの拡大に使う、玉の大きさの倍率の効き具合を取得または設定する。1で玉と同じ倍率になる。
    /// </summary>
    public float ImpactScaleWeight { get; set; } = 0.6f;
    /// <summary>
    /// 狙う相手がいない時に玉が飛ぶ最大距離（m）を取得または設定する。
    /// </summary>
    public float MaximumDistance { get; set; } = 20.0f;
    /// <summary>
    /// 命中時に相手と自分を止めるHit Stop秒数を取得または設定する。
    /// </summary>
    public float HitStop { get; set; } = 0.1f;
    /// <summary>
    /// 命中した瞬間に実行するイベントを取得または設定する。Effectは玉の大きさに合わせて拡大する。
    /// </summary>
    public List<TimelineEvent> ImpactEvents { get; set; } = [];
    /// <summary>
    /// 最大まで溜まった瞬間に実行するイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> FullChargeEvents { get; set; } = [];
    /// <summary>
    /// 最大まで溜めた玉の命中時に、ImpactEventsへ追加で実行するイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> FullImpactEvents { get; set; } = [];

    /// <summary>
    /// 溜めた割合から玉の大きさの倍率を求める。最大未満は線形、最大では跳ね上がった値になる。
    /// </summary>
    /// <param name = "ratio">最大値に対する現在値の割合</param>
    /// <returns>大きさの倍率</returns>
    public float ScaleAt(float ratio) => ratio >= 1.0f ? FullScale : MinimumScale + (ChargedScale - MinimumScale) * Math.Clamp(ratio, 0.0f, 1.0f);
    /// <summary>
    /// 型付きの数値とイベントとDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        if (JustDodgeGauge < 0.0f || damage.Skill(Id, OrbDamageKeys.Charged) < damage.Skill(Id, OrbDamageKeys.Minimum) || damage.Skill(Id, OrbDamageKeys.Full) < damage.Skill(Id, OrbDamageKeys.Charged)) {

            throw new InvalidDataException($"Invalid orb bonus/damage: {path}");

        }

        if (!VisualGroups.ContainsKey("main")) {

            throw new InvalidDataException($"Missing visual group: {path}");

        }

        if (!(GaugeMaximum > 0.0f) || !(GaugePerHit >= 0.0f) || !(GaugePerHeavyHit >= 0.0f) || !(ChargeSeconds > 0.0f) || !(ThrowSeconds > 0.0f) || !(MinimumChargeSeconds >= 0.0f) || MinimumChargeSeconds > ChargeSeconds || !(MinimumScale > 0.0f) || !(ChargedScale >= MinimumScale) || !(FullScale >= ChargedScale) || !(ReleaseTime >= 0.0f) || ReleaseTime > ThrowSeconds || !(FlightSpeed > 0.0f) || !(Stagger >= 0.0f) || !(FullStagger >= 0.0f) || string.IsNullOrWhiteSpace(ChargeAnimation) || string.IsNullOrWhiteSpace(ThrowAnimation) || ChargeWalkAnimation is null || !(ChargeMoveSpeedScale >= 0.0f) || !float.IsFinite(BaseHeight) || !(Radius > 0.0f) || !(ImpactScaleWeight >= 0.0f) || !(MaximumDistance > 0.0f) || !(HitStop >= 0.0f) || ImpactEvents is null || FullChargeEvents is null || FullImpactEvents is null) {

            throw new InvalidDataException($"Invalid Orb skill: {path}");

        }

        ActionTimeline.ValidateEvents(ImpactEvents, null, path);
        damage.ValidateEvents(ImpactEvents, path);
        ActionTimeline.ValidateEvents(FullChargeEvents, null, path);
        damage.ValidateEvents(FullChargeEvents, path);
        ActionTimeline.ValidateEvents(FullImpactEvents, null, path);
        damage.ValidateEvents(FullImpactEvents, path);
        _ = damage.Skill(Id, OrbDamageKeys.Minimum);
        _ = damage.Skill(Id, OrbDamageKeys.Charged);
        _ = damage.Skill(Id, OrbDamageKeys.Full);

    }

}
