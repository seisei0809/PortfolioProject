using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中フィニッシュの移動、Pose、入力、構図を検証して保持する。
/// </summary>
public sealed class BossAerialFinishSettings : IValidatable {

    /// <summary>
    /// 段階ごとの秒数を取得または設定する。
    /// </summary>
    public BossFinishTiming Timing { get; set; } = new();
    /// <summary>
    /// 段階で再生するClip名を取得または設定する。
    /// </summary>
    public BossFinishClips Clips { get; set; } = new();
    /// <summary>
    /// 移動と飛行の距離・速さを取得または設定する。
    /// </summary>
    public BossFinishMotion Motion { get; set; } = new();
    /// <summary>
    /// 撃破の冒頭（中央への跳躍・斬撃の溜めと放出・追従）の時間と距離を取得または設定する。
    /// </summary>
    public BossFinishOpeningSettings Opening { get; set; } = new();
    /// <summary>
    /// 追加で放つ光の本数と経路を取得または設定する。
    /// </summary>
    public BossFinishBarrageSettings Barrage { get; set; } = new();
    /// <summary>
    /// 画面外周から掌へ吸収する光の経路を取得または設定する。
    /// </summary>
    public BossFinishAbsorptionSettings Absorption { get; set; } = new();
    /// <summary>
    /// 背後に育てて発射する球の位置と成長を取得または設定する。
    /// </summary>
    public BossFinishOrbSettings Orb { get; set; } = new();
    /// <summary>
    /// 相対構図の距離・横ずれ・高さ・画角を取得または設定する。
    /// </summary>
    public Dictionary<string, BossFinishShotSettings> Shots { get; set; } = [];
    /// <summary>
    /// 右掌の位置を取得する骨名を取得または設定する。
    /// </summary>
    public string RightHandBone { get; set; } = string.Empty;
    /// <summary>
    /// 掌の前へ光を離す距離を取得または設定する。
    /// </summary>
    public float PalmOffset { get; set; }
    /// <summary>
    /// 成功時に使用する真剣な開口表情idを取得または設定する。
    /// </summary>
    public string ReleaseExpression { get; set; } = string.Empty;
    /// <summary>
    /// 溜め中の表情idを取得または設定する。
    /// </summary>
    public string ChargeExpression { get; set; } = string.Empty;
    /// <summary>
    /// 勝利Poseを保持する間の笑顔の表情idを取得または設定する。
    /// </summary>
    public string VictoryExpression { get; set; } = string.Empty;
    /// <summary>
    /// 単発ボタンの中心位置（画面中央からの基準Pixel）を取得または設定する。
    /// </summary>
    public float[] PromptOffset { get; set; } = [0, 0];
    /// <summary>
    /// 属性idに対応する放出・命中のParticle設定を取得または設定する。
    /// </summary>
    public Dictionary<string, BossFinishParticleSettings> Particles { get; set; } = [];
    /// <summary>
    /// 現在の属性に対応する妖精の表示設定を返す。登録がなければ例外にする。
    /// </summary>
    /// <param name="element">属性の名前</param>
    /// <returns>属性の表示設定</returns>
    internal BossFinishParticleSettings ParticlesFor(string element) => Particles.TryGetValue(element, out BossFinishParticleSettings? found) ? found : throw new InvalidDataException("Finisher particle palette missing for " + element);
    /// <summary>
    /// 命中Effectの大きさを取得または設定する。
    /// </summary>
    public float ImpactScale { get; set; }
    /// <summary>
    /// 必須キー、正の有限値、右手放出時刻、ボタンの表示位置を検証する。
    /// </summary>
    /// <param name="path">Profile内のPath</param>
    public void Validate(string path) {

        SettingsValidation.Part(Timing, path + ".timing");
        SettingsValidation.Part(Motion, path + ".motion");
        SettingsValidation.Part(Clips, path + ".clips");
        SettingsValidation.Part(Barrage, path + ".barrage");
        SettingsValidation.Part(Absorption, path + ".absorption");
        SettingsValidation.Part(Orb, path + ".orb");
        SettingsValidation.Require(Orb.GrowSeconds <= Timing.Intro, path + ".orb.growSeconds", "orb must be ready before input");
        SettingsValidation.Part(Opening, path + ".opening");
        SettingsValidation.Require(Barrage.LaunchWindow < Timing.Flight, path + ".barrage.launchWindow", "launch window must end before impact");
        SettingsValidation.NotNull(Shots, path + ".shots", "shot table required");
        foreach (string shot in new[] { "leap", "slashCharge", "slashRelease", "slashFollow", "arrival", "jump", "charge", "face", "flight", "impact", "pair", "kneel", "standUp", "reveal", "peace" }) {

            SettingsValidation.Require(Shots.TryGetValue(shot, out BossFinishShotSettings? settings) && settings is not null, path + ".shots." + shot, "shot required");
            Shots[shot].Validate(path + ".shots." + shot);

        }
        SettingsValidation.Text(RightHandBone, path + ".rightHandBone");
        SettingsValidation.Text(ReleaseExpression, path + ".releaseExpression");
        SettingsValidation.Text(ChargeExpression, path + ".chargeExpression");
        SettingsValidation.Text(VictoryExpression, path + ".victoryExpression");
        SettingsValidation.Number(PalmOffset, path + ".palmOffset", 0.0f);
        SettingsValidation.Require(PromptOffset is { Length: 2 } && PromptOffset.All(float.IsFinite), path + ".promptOffset", "two finite pixel coordinates required");
        SettingsValidation.Require(Particles is { Count: > 0 }, path + ".particles", "attribute particle palettes required");
        foreach ((string id, BossFinishParticleSettings palette) in Particles) {

            SettingsValidation.Text(id, path + ".particles");
            SettingsValidation.Part(palette, path + ".particles." + id);

        }
        SettingsValidation.Number(ImpactScale, path + ".impactScale", 0, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
