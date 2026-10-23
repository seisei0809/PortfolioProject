using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フィニッシュの時間設定を保持する。
/// </summary>
public sealed class BossFinishTiming : IValidatable {

    /// <summary>
    /// 背後へ抜ける秒数を取得または設定する。
    /// </summary>
    public float Pass { get; set; }
    /// <summary>
    /// 背後へ到着した姿を跳躍前に見せる実秒数を取得または設定する。
    /// </summary>
    public float ArrivalHold { get; set; }
    /// <summary>
    /// 跳躍の秒数を取得または設定する。
    /// </summary>
    public float Jump { get; set; }
    /// <summary>
    /// 接地した踏み切りを見せてから上昇する実秒数を取得または設定する。
    /// </summary>
    public float Takeoff { get; set; }
    /// <summary>
    /// 妖精が集まり切る秒数を取得または設定する。
    /// </summary>
    public float Gather { get; set; }
    /// <summary>
    /// 入力前の案内秒数を取得または設定する。
    /// </summary>
    public float Intro { get; set; }
    /// <summary>
    /// 押下後に顔アップで構えを見せ、掌打を始めるまで待つ実秒数を取得または設定する。
    /// </summary>
    public float FaceHold { get; set; }
    /// <summary>
    /// 掌打の開始から発射する秒数を取得または設定する。
    /// </summary>
    public float LaunchAt { get; set; }
    /// <summary>
    /// 掌から胸まで飛ぶ秒数を取得または設定する。
    /// </summary>
    public float Flight { get; set; }
    /// <summary>
    /// 命中時の停止秒数を取得または設定する。
    /// </summary>
    public float HitStop { get; set; }
    /// <summary>
    /// 着地までの秒数を取得または設定する。
    /// </summary>
    public float Land { get; set; }
    /// <summary>
    /// 停止解除後に倒れ込みをスロー再生する実秒数を取得または設定する。
    /// </summary>
    public float DeathSlowSeconds { get; set; }
    /// <summary>
    /// スロー中の再生速度の倍率を取得または設定する。
    /// </summary>
    public float DeathSlowScale { get; set; }
    /// <summary>
    /// スローから通常速度へ戻す実秒数を取得または設定する。
    /// </summary>
    public float DeathSlowEaseSeconds { get; set; }
    /// <summary>
    /// 着地Clipの先頭から、片膝をついた姿勢で止める時刻（Clip内の秒）を取得または設定する。
    /// </summary>
    public float KneelHoldTime { get; set; }
    /// <summary>
    /// 着地から、片膝の姿勢を解いて立ち上がるまでに必要な最短の実秒数を取得または設定する。
    /// </summary>
    public float KneelMinSeconds { get; set; }
    /// <summary>
    /// 勝利の演出の開始から、決めの瞬間（寄り・突きの揺れ・勝利表示）までのClip内の時刻（実時間はRevealSpeedで割る）を取得または設定する。
    /// </summary>
    public float PeaceAt { get; set; }
    /// <summary>
    /// 勝利の演出の開始から、繰り返しの決めPoseへ移るまでのClip内の時刻（実時間はRevealSpeedで割る）を取得または設定する。
    /// </summary>
    public float RevealSeconds { get; set; }
    /// <summary>
    /// 腕を広げる見せるClipの再生速度倍率を取得または設定する。PeaceAt / RevealSecondsはClip内の時刻で書き、実時間はこの倍率で割る。
    /// </summary>
    public float RevealSpeed { get; set; }
    /// <summary>
    /// 決めの瞬間の突きの揺れの実秒数を取得または設定する。
    /// </summary>
    public float PunchShakeSeconds { get; set; }
    /// <summary>
    /// 決めの瞬間の突きの揺れの最大振幅（m）を取得または設定する。
    /// </summary>
    public float PunchShakeAmplitude { get; set; }
    /// <summary>
    /// 必須値を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        SettingsValidation.Number(Pass, path + ".pass", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ArrivalHold, path + ".arrivalHold", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Jump, path + ".jump", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Takeoff, path + ".takeoff", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(Takeoff < Jump, path + ".takeoff", "takeoff must end before jump");
        SettingsValidation.Number(Gather, path + ".gather", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Intro, path + ".intro", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(FaceHold, path + ".faceHold", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LaunchAt, path + ".launchAt", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Flight, path + ".flight", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(HitStop, path + ".hitStop", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Land, path + ".land", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(DeathSlowSeconds, path + ".deathSlowSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(DeathSlowScale, path + ".deathSlowScale", 0, 1, inclusiveMinimum: false);
        SettingsValidation.Number(DeathSlowEaseSeconds, path + ".deathSlowEaseSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(KneelHoldTime, path + ".kneelHoldTime", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(KneelMinSeconds, path + ".kneelMinSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PeaceAt, path + ".peaceAt", 0);
        SettingsValidation.Number(RevealSeconds, path + ".revealSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(PeaceAt < RevealSeconds, path + ".peaceAt", "peaceAt must come before revealSeconds");
        SettingsValidation.Number(RevealSpeed, path + ".revealSpeed", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PunchShakeSeconds, path + ".punchShakeSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PunchShakeAmplitude, path + ".punchShakeAmplitude", 0);

    }

}

