using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPの区切り（最後の形態の前）で入る膝つき・決めの一撃・のけぞりの演出の時間と位置を持つ。
/// </summary>
public sealed class BossPhaseBreakSettings : IValidatable {

    /// <summary>
    /// 決めの一撃のPlayerのClip名を取得または設定する。
    /// </summary>
    public string PlayerClip { get; set; } = string.Empty;
    /// <summary>
    /// 攻撃入力から構えを見せ、アッパーを始めるまでの秒数を取得または設定する。Playerはこの間にボスのあごの真下へ滑る。
    /// </summary>
    public float ReadySeconds { get; set; }
    /// <summary>
    /// 攻撃入力から構えを見せるPlayerのClip名を取得または設定する。
    /// </summary>
    public string ReadyClip { get; set; } = string.Empty;
    /// <summary>
    /// 到着点を、攻撃入力時点のボスのあごを地面へ投影した点からPlayer側へずらす距離（m）を取得または設定する。
    /// </summary>
    public float ApproachChinOffset { get; set; }
    /// <summary>
    /// Playerがボスのあごの真下へ滑る秒数を取得または設定する。構えの時間の中に収める。
    /// </summary>
    public float ApproachSeconds { get; set; }
    /// <summary>
    /// 妖精の束を放つ時刻（アッパー開始からの秒数）を取得または設定する。踏み切りの後にする。
    /// </summary>
    public float ReleaseSeconds { get; set; }
    /// <summary>
    /// 踏み切りの秒数（アッパー開始からの秒数）を取得または設定する。この時からPlayerが頂点へ跳び上がる。
    /// </summary>
    public float TakeoffSeconds { get; set; }
    /// <summary>
    /// 頂点に達する秒数（アッパー開始からの秒数）を取得または設定する。
    /// </summary>
    public float ApexSeconds { get; set; }
    /// <summary>
    /// 着地の秒数（アッパー開始からの秒数）を取得または設定する。この時にPlayerは到着点へ戻る。
    /// </summary>
    public float LandSeconds { get; set; }
    /// <summary>
    /// 踏み切りから着地までの頂点の高さ（m）を取得または設定する。
    /// </summary>
    public float HopHeight { get; set; }
    /// <summary>
    /// 妖精の束が届く顎の位置を、ボスの顔の骨から下へずらす距離（m、負の値で下）を取得または設定する。
    /// </summary>
    public float ChinOffsetY { get; set; }
    /// <summary>
    /// 叩き込みで放つ妖精の束を取得または設定する。
    /// </summary>
    public BossPhaseBreakFairySettings FairyStream { get; set; } = new();
    /// <summary>
    /// 命中の瞬間にボスのあごへ出す共通のParticle Effectを取得または設定する。
    /// </summary>
    public List<BossPhaseBreakEffectSettings> ImpactEffects { get; set; } = [];
    /// <summary>
    /// 命中の瞬間に、Playerの属性色の強攻撃の命中エフェクトを属性idごとに取得または設定する。
    /// </summary>
    public Dictionary<string, BossPhaseBreakEffectSettings> ImpactElementEffects { get; set; } = [];
    /// <summary>
    /// 命中の瞬間に出す画面の閃光のScreen Effect Pathを取得または設定する。
    /// </summary>
    public string ImpactScreenEffect { get; set; } = string.Empty;
    /// <summary>
    /// 命中の後、ヒットストップが終わってから時間を遅くする倍率を取得または設定する。
    /// </summary>
    public float ImpactSlowScale { get; set; }
    /// <summary>
    /// 時間を遅くしておく実時間の秒数を取得または設定する。
    /// </summary>
    public float ImpactSlowSeconds { get; set; }
    /// <summary>
    /// 時間の遅れから除外する時間Group名を取得または設定する。
    /// </summary>
    public List<string> ImpactSlowExemptGroups { get; set; } = [];
    /// <summary>
    /// 命中の時、ボスがPlayerから離れる距離（m）を取得または設定する。
    /// </summary>
    public float KnockbackDistance { get; set; }
    /// <summary>
    /// 叩き込んだ時のヒットストップの秒数を取得または設定する。
    /// </summary>
    public float HitStopSeconds { get; set; }
    /// <summary>
    /// のけぞりの後、覚醒の演出へ進むまでの秒数を取得または設定する。
    /// </summary>
    public float RecoilSeconds { get; set; }
    /// <summary>
    /// ボタンの案内を出す頭の上の高さ（m、頭の骨から）を取得または設定する。
    /// </summary>
    public float PromptHeight { get; set; }
    /// <summary>
    /// 叩き込んだ時の揺れの最大振幅（m）を取得または設定する。
    /// </summary>
    public float ShakeAmplitude { get; set; }
    /// <summary>
    /// 叩き込んだ時の揺れの周波数（Hz）を取得または設定する。
    /// </summary>
    public float ShakeFrequency { get; set; }
    /// <summary>
    /// 揺れを続ける秒数を取得または設定する。
    /// </summary>
    public float ShakeSeconds { get; set; }
    /// <summary>
    /// 接近と叩き込みの構図を取得または設定する。
    /// </summary>
    public BossPhaseBreakCameraSettings Camera { get; set; } = new();
    /// <summary>
    /// 決めの一撃の溜めの間にPlayerへ出す表情の名前を取得または設定する。
    /// </summary>
    public string CrouchExpression { get; set; } = string.Empty;
    /// <summary>
    /// 放出の瞬間から命中の後の終わりまでPlayerへ出す表情の名前を取得または設定する。
    /// </summary>
    public string ReleaseExpression { get; set; } = string.Empty;
    /// <summary>
    /// 放出の瞬間にPlayerだけを止める実時間（秒）を取得または設定する。拳が伸び切った姿勢を一瞬見せるために使う。
    /// </summary>
    public float ReleasePoseHoldSeconds { get; set; }
    /// <summary>
    /// 命中の後、右拳の光を残す秒数を取得または設定する。
    /// </summary>
    public float FistGlowAfterHitSeconds { get; set; }
    /// <summary>
    /// 踏み切りから命中の後まで右拳にまとわせる光を属性idごとに取得または設定する。
    /// </summary>
    public Dictionary<string, BossPhaseBreakEffectSettings> FistGlowEffects { get; set; } = [];
    /// <summary>
    /// 値の範囲と構図を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(PlayerClip, $"{path}.playerClip");
        SettingsValidation.Number(ReadySeconds, $"{path}.readySeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(ReadyClip, $"{path}.readyClip");
        SettingsValidation.Number(ApproachChinOffset, $"{path}.approachChinOffset", 0.0f);
        SettingsValidation.Number(ApproachSeconds, $"{path}.approachSeconds", 0.0f, ReadySeconds, inclusiveMinimum: false);
        SettingsValidation.Number(TakeoffSeconds, $"{path}.takeoffSeconds", 0.0f);
        SettingsValidation.Number(LandSeconds, $"{path}.landSeconds", TakeoffSeconds, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ReleaseSeconds, $"{path}.releaseSeconds", TakeoffSeconds, LandSeconds, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(ApexSeconds, $"{path}.apexSeconds", TakeoffSeconds, LandSeconds, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(HopHeight, $"{path}.hopHeight", 0.0f);
        SettingsValidation.Number(ChinOffsetY, $"{path}.chinOffsetY", float.NegativeInfinity);
        SettingsValidation.Part(FairyStream, $"{path}.fairyStream");
        SettingsValidation.Number(HitStopSeconds, $"{path}.hitStopSeconds", 0.0f);
        SettingsValidation.Number(RecoilSeconds, $"{path}.recoilSeconds", 0.0f);
        SettingsValidation.Number(PromptHeight, $"{path}.promptHeight", 0.0f);
        SettingsValidation.Number(ShakeAmplitude, $"{path}.shakeAmplitude", 0.0f);
        SettingsValidation.Number(ShakeFrequency, $"{path}.shakeFrequency", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ShakeSeconds, $"{path}.shakeSeconds", 0.0f);
        SettingsValidation.Part(Camera, $"{path}.camera");
        SettingsValidation.Text(CrouchExpression, $"{path}.crouchExpression");
        SettingsValidation.Text(ReleaseExpression, $"{path}.releaseExpression");
        SettingsValidation.Number(ReleasePoseHoldSeconds, $"{path}.releasePoseHoldSeconds", 0.0f);
        SettingsValidation.Number(FistGlowAfterHitSeconds, $"{path}.fistGlowAfterHitSeconds", 0.0f);
        SettingsValidation.Require(FistGlowEffects is { Count: > 0 }, $"{path}.fistGlowEffects", "fist glow effects required");
        foreach (KeyValuePair<string, BossPhaseBreakEffectSettings> glow in FistGlowEffects) {

            SettingsValidation.Text(glow.Key, $"{path}.fistGlowEffects.key");
            SettingsValidation.Part(glow.Value, $"{path}.fistGlowEffects.{glow.Key}");

        }
        SettingsValidation.NotNull(ImpactEffects, $"{path}.impactEffects", "impact effects required");
        for (int index = 0; index < ImpactEffects.Count; ++index) {

            SettingsValidation.Part(ImpactEffects[index], $"{path}.impactEffects[{index}]");

        }
        SettingsValidation.Require(ImpactElementEffects is { Count: > 0 }, $"{path}.impactElementEffects", "element impact effects required");
        foreach (KeyValuePair<string, BossPhaseBreakEffectSettings> effect in ImpactElementEffects) {

            SettingsValidation.Text(effect.Key, $"{path}.impactElementEffects.key");
            SettingsValidation.Part(effect.Value, $"{path}.impactElementEffects.{effect.Key}");

        }
        SettingsValidation.Text(ImpactScreenEffect, $"{path}.impactScreenEffect");
        SettingsValidation.Number(ImpactSlowScale, $"{path}.impactSlowScale", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ImpactSlowSeconds, $"{path}.impactSlowSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.NotNull(ImpactSlowExemptGroups, $"{path}.impactSlowExemptGroups", "exempt groups required");
        SettingsValidation.Number(KnockbackDistance, $"{path}.knockbackDistance", 0.0f);

    }
    /// <summary>
    /// 現在の属性の命中エフェクトを取得する。登録が無ければ例外にする。
    /// </summary>
    /// <param name="element">現在の属性id</param>
    /// <returns>命中エフェクトの設定</returns>
    internal BossPhaseBreakEffectSettings ImpactElementEffectFor(string element) => ImpactElementEffects.TryGetValue(element, out BossPhaseBreakEffectSettings? found)
        ? found : throw new InvalidDataException("Phase break impact effect missing for " + element);
    /// <summary>
    /// 現在の属性の右拳の光を取得する。登録が無ければ例外にする。
    /// </summary>
    /// <param name="element">現在の属性id</param>
    /// <returns>右拳の光の設定</returns>
    internal BossPhaseBreakEffectSettings FistGlowEffectFor(string element) => FistGlowEffects.TryGetValue(element, out BossPhaseBreakEffectSettings? found)
        ? found : throw new InvalidDataException("Phase break fist glow missing for " + element);

}
