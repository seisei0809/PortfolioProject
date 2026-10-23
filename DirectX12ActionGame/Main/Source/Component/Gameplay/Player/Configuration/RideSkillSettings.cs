namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 閃光のスキル。黄色の妖精の群れに乗って高速で移動し、近くの敵へ妖精を自動で撃つ。
/// </summary>
public sealed class RideSkillSettings : SkillSettings {

    /// <summary>
    /// ジャスト回避で同時に発射する反撃の設定を取得または設定する。
    /// </summary>
    public required FunnelCounterSettings JustDodgeCounter { get; set; }
    /// <summary>
    /// 乗っていられる秒数を取得または設定する。
    /// </summary>
    public required float Duration { get; set; }
    /// <summary>
    /// 降りてから次に乗れるまでの秒数を取得または設定する。
    /// </summary>
    public required float Cooldown { get; set; }
    /// <summary>
    /// 乗っている間の移動速度（m/s）を取得または設定する。
    /// </summary>
    public required float Speed { get; set; }
    /// <summary>
    /// 乗っている間に体を持ち上げる高さ（m）を取得または設定する。
    /// </summary>
    public required float Height { get; set; }
    /// <summary>
    /// 乗っている間のAnimation名を取得または設定する。
    /// </summary>
    public required string Animation { get; set; }
    /// <summary>
    /// 新しい妖精を撃ち出す間隔（秒）を取得または設定する。
    /// </summary>
    public required float ShotInterval { get; set; }
    /// <summary>
    /// 撃ち出した妖精が敵へ届くまでの秒数を取得または設定する。
    /// </summary>
    public required float ShotSeconds { get; set; }
    /// <summary>
    /// 撃ち出した妖精が届いた位置で再生するEffect JSONのPack内Pathを取得または設定する。空なら出さない。
    /// </summary>
    public required string ShotEffect { get; set; }
    /// <summary>
    /// 狙う敵がいない時に、Playerの正面へ撃つ距離（m）を取得または設定する。
    /// </summary>
    public required float AimFallbackDistance { get; set; }
    /// <summary>
    /// 撃ち出す位置のPlayerからの水平距離（m）を取得または設定する。
    /// </summary>
    public required float FunnelStartRadius { get; set; }
    /// <summary>
    /// 撃ち出す位置の足元からの高さの最小値（m）を取得または設定する。
    /// </summary>
    public required float FunnelStartHeight { get; set; }
    /// <summary>
    /// 撃ち出す位置の高さに、撃つたびに加える揺らぎの幅（m）を取得または設定する。
    /// </summary>
    public required float FunnelStartHeightRange { get; set; }
    /// <summary>
    /// 曲線の制御点を、撃ち出す位置から相手の方向に対して横へ離す距離（m）を取得または設定する。撃つたびに左右を入れ替える。
    /// </summary>
    public required float FunnelArcSide { get; set; }
    /// <summary>
    /// 曲線の制御点を、撃ち出す位置から上へ離す距離（m）を取得または設定する。
    /// </summary>
    public required float FunnelArcUp { get; set; }
    /// <summary>
    /// 乗っている妖精の群れを、Playerの足元から持ち上げる高さの割合（Heightに対する比）を取得または設定する。
    /// </summary>
    public required float SwarmHeightRatio { get; set; }
    /// <summary>
    /// 撃ち出す位置をPlayerのまわりに散らす、1発ごとの回転角（ラジアン）を取得または設定する。黄金角を使うと同じ向きが重なりにくい。
    /// </summary>
    public required float FunnelLaunchAngleStep { get; set; }
    /// <summary>
    /// 撃ち出す高さを、発射の角度に応じて上下させる波の周波数（角度に掛ける倍率）を取得または設定する。
    /// </summary>
    public required float FunnelHeightWaveFrequency { get; set; }
    /// <summary>
    /// 型付きの数値・参照・イベントと必要なDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        SettingsValidation.Finite(Duration, path + ".duration");
        SettingsValidation.Finite(Cooldown, path + ".cooldown");
        SettingsValidation.Finite(Speed, path + ".speed");
        SettingsValidation.Finite(Height, path + ".height");
        SettingsValidation.Finite(ShotInterval, path + ".shotInterval");
        SettingsValidation.Finite(ShotSeconds, path + ".shotSeconds");
        SettingsValidation.Finite(AimFallbackDistance, path + ".aimFallbackDistance");
        SettingsValidation.Finite(FunnelStartRadius, path + ".funnelStartRadius");
        SettingsValidation.Finite(FunnelStartHeight, path + ".funnelStartHeight");
        SettingsValidation.Finite(FunnelStartHeightRange, path + ".funnelStartHeightRange");
        SettingsValidation.Finite(FunnelArcSide, path + ".funnelArcSide");
        SettingsValidation.Finite(FunnelArcUp, path + ".funnelArcUp");
        SettingsValidation.Finite(SwarmHeightRatio, path + ".swarmHeightRatio");
        SettingsValidation.Finite(FunnelLaunchAngleStep, path + ".funnelLaunchAngleStep");
        SettingsValidation.Finite(FunnelHeightWaveFrequency, path + ".funnelHeightWaveFrequency");
        SettingsValidation.Require(VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Main) && VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Projectiles) && VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Counter), path + ".visualGroups", "main, projectiles and counter visual groups required");

        SettingsValidation.Require(Duration > 0.0f, path + ".duration", "positive number required");
        SettingsValidation.Require(Cooldown >= 0.0f, path + ".cooldown", "non-negative number required");
        SettingsValidation.Require(Speed > 0.0f, path + ".speed", "positive number required");
        SettingsValidation.NotNull(Animation, path + ".animation", "text required");
        SettingsValidation.Require(ShotInterval > 0.0f, path + ".shotInterval", "positive number required");
        SettingsValidation.Require(ShotSeconds > 0.0f, path + ".shotSeconds", "positive number required");
        SettingsValidation.NotNull(ShotEffect, path + ".shotEffect", "text required");
        SettingsValidation.Require(AimFallbackDistance >= 0.0f, path + ".aimFallbackDistance", "non-negative number required");
        SettingsValidation.Require(FunnelStartRadius >= 0.0f, path + ".funnelStartRadius", "non-negative number required");
        SettingsValidation.Require(FunnelStartHeightRange >= 0.0f, path + ".funnelStartHeightRange", "non-negative number required");
        SettingsValidation.Require(SwarmHeightRatio >= 0.0f, path + ".swarmHeightRatio", "non-negative number required");

        _ = damage.Skill(Id, RideDamageKeys.Shot);
        _ = damage.Skill(Id, RideDamageKeys.Counter);
        SettingsValidation.Part(JustDodgeCounter, path + ".justDodgeCounter");

    }

}
