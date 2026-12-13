using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあい（連打のQTE）の設定。最後のHPを削り切った時だけ使い、連打の進行・見た目・失敗時の回復を持つ。
/// </summary>
public sealed class OrcQteSettings : IValidatable, IQteInputSettings {

    /// <summary>
    /// せめぎあい中のボスとPlayerの距離（m）を取得または設定する。
    /// </summary>
    public float ClashDistance { get; set; }
    /// <summary>
    /// 接点の高さ（m、足元から）を取得または設定する。Cameraの狙いと火花の位置に使う。
    /// </summary>
    public float ContactHeight { get; set; }
    /// <summary>
    /// とどめのせめぎあいの間、HPを止めておく値（HPそのもの、0より大きい）を取得または設定する。
    /// </summary>
    public float FinalHealth { get; set; }
    /// <summary>
    /// 結果が出てから演出カメラを通常へ戻すまでの秒数を取得または設定する。
    /// </summary>
    public float CameraReleaseSeconds { get; set; }
    /// <summary>
    /// 接点へ流れ込んだ妖精が、接点の周りで動く半径を、通常の周回の何倍にするかを取得または設定する。
    /// </summary>
    public float FairyGatherRadiusScale { get; set; } = 1.0f;
    /// <summary>
    /// 妖精がPlayerから接点へ流れ込んで戻るまでの1周の秒数を取得または設定する。
    /// </summary>
    public float FairyStreamSeconds { get; set; }
    /// <summary>
    /// 入力の瞬間に妖精が接点へ集まる半径の倍率を取得または設定する。小さいほど強く突っ込む。
    /// </summary>
    public float FairyPressRadiusScale { get; set; } = 1.0f;
    /// <summary>
    /// 入力の押し込み演出が1秒に弱まる量を取得または設定する。
    /// </summary>
    public float PulseDecayPerSecond { get; set; }
    /// <summary>
    /// せめぎあい中に入力の有無にかかわらず衝撃波と音を出す間隔（秒）を取得または設定する。
    /// </summary>
    public float ShockwaveIntervalSeconds { get; set; }
    /// <summary>
    /// 押し勝った瞬間の破裂の音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string WinSound { get; set; } = string.Empty;
    /// <summary>
    /// 押し負けた瞬間の音のIDを取得または設定する。空文字なら鳴らさない。
    /// </summary>
    public string LoseSound { get; set; } = string.Empty;
    /// <summary>
    /// 正しい入力が何回続くごとに、短いスローモーションを入れるかを取得または設定する。
    /// </summary>
    public int StreakSlowEvery { get; set; }
    /// <summary>
    /// 正しい入力の連続で入れるスローモーションの時間倍率を取得または設定する。
    /// </summary>
    public float StreakSlowScale { get; set; }
    /// <summary>
    /// 正しい入力の連続で入れるスローモーションの継続秒数を取得または設定する。
    /// </summary>
    public float StreakSlowSeconds { get; set; }
    /// <summary>
    /// スローモーションを戻す秒数を取得または設定する。
    /// </summary>
    public float SlowEaseSeconds { get; set; }
    /// <summary>
    /// 押し合いの開始前に、指示を見せる猶予の秒数を取得または設定する。猶予中の入力は数えない。
    /// </summary>
    public float IntroSeconds { get; set; }
    /// <summary>
    /// 押し合い中にPlayerが取るポーズのClip名を取得または設定する。手を前へ突き出すClipを使う。
    /// </summary>
    public string PlayerClip { get; set; } = string.Empty;
    /// <summary>
    /// 押し合い中のPlayerの表情idを取得または設定する。face.expressionsに登録された名前。
    /// </summary>
    public string PlayerExpression { get; set; } = string.Empty;
    /// <summary>
    /// 正しい入力を決めた時のPlayerの表情idを取得または設定する。
    /// </summary>
    public string PlayerShoutExpression { get; set; } = string.Empty;
    /// <summary>
    /// 押し勝った時のPlayerの表情idを取得または設定する。
    /// </summary>
    public string PlayerWinExpression { get; set; } = string.Empty;
    /// <summary>
    /// 押し負けた時のPlayerの表情idを取得または設定する。
    /// </summary>
    public string PlayerLoseExpression { get; set; } = string.Empty;
    /// <summary>
    /// 正しい入力の表情を保つ秒数を取得または設定する。
    /// </summary>
    public float ShoutSeconds { get; set; }
    /// <summary>
    /// Playerの顔を映すカメラが追う頭の骨名を取得または設定する。
    /// </summary>
    public string PlayerFaceBone { get; set; } = string.Empty;
    /// <summary>
    /// 頭の骨から注視位置を上へずらす距離（m）を取得または設定する。
    /// </summary>
    public float PlayerFaceOffsetY { get; set; }
    /// <summary>
    /// 連打の入力方式のtypeを取得または設定する。QteInputRegistryに登録された名前。
    /// </summary>
    public string InputType { get; set; } = string.Empty;
    /// <summary>
    /// 連打の開始時のせめぎあいゲージ（0より大きく1より小さい）を取得または設定する。
    /// </summary>
    public float StartGauge { get; set; }
    /// <summary>
    /// 連打をしない間にゲージがボスへ押し戻される量（毎秒）を取得または設定する。
    /// </summary>
    public float DrainPerSecond { get; set; }
    /// <summary>
    /// 負けるたびに、押さない間に減る速さへ掛ける倍率（0より大きく1以下）を取得または設定する。
    /// </summary>
    public float DrainScalePerFailure { get; set; }
    /// <summary>
    /// 押さない間に減る速さの下限（毎秒）を取得または設定する。負けを重ねても、これより遅くはならない。
    /// </summary>
    public float DrainMinimumPerSecond { get; set; }
    /// <summary>
    /// 攻撃ボタンを1回押すごとにゲージがPlayerの側へ増える量を取得または設定する。
    /// </summary>
    public float PressGain { get; set; }
    /// <summary>
    /// 連打で負けた時にボスが回復するHPの最大HPに対する割合を取得または設定する。
    /// </summary>
    public float BossRecoverRatio { get; set; }
    /// <summary>
    /// 値の範囲と入力方式を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ClashDistance, $"{path}.clashDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ContactHeight, $"{path}.contactHeight", 0.0f);
        SettingsValidation.Number(FinalHealth, $"{path}.finalHealth", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(CameraReleaseSeconds, $"{path}.cameraReleaseSeconds", 0.0f);
        SettingsValidation.Number(FairyGatherRadiusScale, $"{path}.fairyGatherRadiusScale", 0.0f,
            float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(FairyStreamSeconds, $"{path}.fairyStreamSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(FairyPressRadiusScale, $"{path}.fairyPressRadiusScale", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(PulseDecayPerSecond, $"{path}.pulseDecayPerSecond", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ShockwaveIntervalSeconds, $"{path}.shockwaveIntervalSeconds", 0.0f,
            float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(WinSound is not null && LoseSound is not null, $"{path}.winSound",
            "音のIDはnullにせず、鳴らさない場合は空文字を指定してください。");
        SettingsValidation.Require(StreakSlowEvery >= 1, $"{path}.streakSlowEvery", "1以上を指定してください。");
        SettingsValidation.Number(StreakSlowScale, $"{path}.streakSlowScale", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(StreakSlowSeconds, $"{path}.streakSlowSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(SlowEaseSeconds, $"{path}.slowEaseSeconds", 0.0f);
        SettingsValidation.Number(IntroSeconds, $"{path}.introSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(PlayerClip, $"{path}.playerClip");
        SettingsValidation.Text(PlayerExpression, $"{path}.playerExpression");
        SettingsValidation.Text(PlayerShoutExpression, $"{path}.playerShoutExpression");
        SettingsValidation.Text(PlayerWinExpression, $"{path}.playerWinExpression");
        SettingsValidation.Text(PlayerLoseExpression, $"{path}.playerLoseExpression");
        SettingsValidation.Number(ShoutSeconds, $"{path}.shoutSeconds", 0.0f);
        SettingsValidation.Text(PlayerFaceBone, $"{path}.playerFaceBone");
        SettingsValidation.Number(PlayerFaceOffsetY, $"{path}.playerFaceOffsetY", float.NegativeInfinity);
        SettingsValidation.Number(StartGauge, $"{path}.startGauge", 0.0f, 1.0f, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(DrainPerSecond, $"{path}.drainPerSecond", 0.0f);
        SettingsValidation.Number(DrainScalePerFailure, $"{path}.drainScalePerFailure", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(DrainMinimumPerSecond, $"{path}.drainMinimumPerSecond", 0.0f);
        SettingsValidation.Number(PressGain, $"{path}.pressGain", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(BossRecoverRatio, $"{path}.bossRecoverRatio", 0.0f, 1.0f);
        QteInputRegistry.Validate(this, $"{path}.inputType");

    }

}
