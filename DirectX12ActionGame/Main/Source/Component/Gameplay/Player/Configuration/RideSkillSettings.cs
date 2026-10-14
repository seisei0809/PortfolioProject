namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 閃光のスキル。黄色の妖精の群れに乗って高速で移動し、近くの敵へ妖精を自動で撃つ。
/// </summary>
public sealed class RideSkillSettings : SkillSettings {

    /// <summary>
    /// ジャスト回避で同時に発射する反撃の設定を取得または設定する。
    /// </summary>
    public FunnelCounterSettings JustDodgeCounter { get; set; } = null!;
    /// <summary>
    /// 乗っていられる秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; } = 4.0f;
    /// <summary>
    /// 降りてから次に乗れるまでの秒数を取得または設定する。
    /// </summary>
    public float Cooldown { get; set; } = 6.0f;
    /// <summary>
    /// 乗っている間の移動速度（m/s）を取得または設定する。
    /// </summary>
    public float Speed { get; set; } = 9.0f;
    /// <summary>
    /// 乗っている間に体を持ち上げる高さ（m）を取得または設定する。
    /// </summary>
    public float Height { get; set; } = 0.6f;
    /// <summary>
    /// 乗っている間のAnimation名を取得または設定する。
    /// </summary>
    public string Animation { get; set; } = string.Empty;
    /// <summary>
    /// 新しい妖精を撃ち出す間隔（秒）を取得または設定する。
    /// </summary>
    public float ShotInterval { get; set; } = 0.08f;
    /// <summary>
    /// 自動で狙う敵の最大距離（m）を取得または設定する。
    /// </summary>
    public float ShotRange { get; set; } = 10.0f;
    /// <summary>
    /// 撃ち出した妖精が敵へ届くまでの秒数を取得または設定する。
    /// </summary>
    public float ShotSeconds { get; set; } = 0.9f;
    /// <summary>
    /// 撃ち出した妖精が届いた位置で再生するEffect JSONのPack内Pathを取得または設定する。空なら出さない。
    /// </summary>
    public string ShotEffect { get; set; } = string.Empty;
    /// <summary>
    /// 狙う敵がいない時に、Playerの正面へ撃つ距離（m）を取得または設定する。
    /// </summary>
    public float AimFallbackDistance { get; set; } = 8.0f;
    /// <summary>
    /// 撃ち出す位置のPlayerからの水平距離（m）を取得または設定する。
    /// </summary>
    public float FunnelStartRadius { get; set; } = 1.5f;
    /// <summary>
    /// 撃ち出す位置の足元からの高さの最小値（m）を取得または設定する。
    /// </summary>
    public float FunnelStartHeight { get; set; } = 1.2f;
    /// <summary>
    /// 撃ち出す位置の高さに、撃つたびに加える揺らぎの幅（m）を取得または設定する。
    /// </summary>
    public float FunnelStartHeightRange { get; set; } = 0.8f;
    /// <summary>
    /// 曲線の制御点を、撃ち出す位置から相手の方向に対して横へ離す距離（m）を取得または設定する。撃つたびに左右を入れ替える。
    /// </summary>
    public float FunnelArcSide { get; set; } = 7.0f;
    /// <summary>
    /// 曲線の制御点を、撃ち出す位置から上へ離す距離（m）を取得または設定する。
    /// </summary>
    public float FunnelArcUp { get; set; } = 4.0f;
    /// <summary>
    /// 乗っている妖精の群れを、Playerの足元から持ち上げる高さの割合（Heightに対する比）を取得または設定する。
    /// </summary>
    public float SwarmHeightRatio { get; set; } = 0.5f;
    /// <summary>
    /// 撃ち出す位置をPlayerのまわりに散らす、1発ごとの回転角（ラジアン）を取得または設定する。黄金角を使うと同じ向きが重なりにくい。
    /// </summary>
    public float FunnelLaunchAngleStep { get; set; } = 2.39996f;
    /// <summary>
    /// 撃ち出す高さを、発射の角度に応じて上下させる波の周波数（角度に掛ける倍率）を取得または設定する。
    /// </summary>
    public float FunnelHeightWaveFrequency { get; set; } = 1.7f;

    /// <summary>
    /// 型付きの数値・参照・イベントと必要なDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        if (!VisualGroups.ContainsKey("main") || !VisualGroups.ContainsKey("projectiles") || !VisualGroups.ContainsKey("counter")) {

            throw new InvalidDataException($"Missing visual group: {path}");

        }

        if (!(Duration > 0.0f) || !(Cooldown >= 0.0f) || !(Speed > 0.0f) || !float.IsFinite(Height) || Animation is null || !(ShotInterval > 0.0f) || !(ShotRange > 0.0f) || !(ShotSeconds > 0.0f) || ShotEffect is null || !(AimFallbackDistance >= 0.0f) || !(FunnelStartRadius >= 0.0f) || !float.IsFinite(FunnelStartHeight) || !(FunnelStartHeightRange >= 0.0f) || !float.IsFinite(FunnelArcSide) || !float.IsFinite(FunnelArcUp) || !(SwarmHeightRatio >= 0.0f) || !float.IsFinite(FunnelLaunchAngleStep) || !float.IsFinite(FunnelHeightWaveFrequency)) {

            throw new InvalidDataException($"Invalid Ride skill: {path}");

        }

        _ = damage.Skill(Id, RideDamageKeys.Shot);
        _ = damage.Skill(Id, RideDamageKeys.Counter);
        SettingsValidation.Part(JustDodgeCounter, path + ".justDodgeCounter");

    }

}
