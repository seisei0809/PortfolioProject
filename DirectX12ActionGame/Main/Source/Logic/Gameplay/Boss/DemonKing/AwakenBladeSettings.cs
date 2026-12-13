using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 覚醒したプレイヤーの光の刃の一閃の設定。手から妖精の光の刃を伸ばし、斜めに振り下ろして、射程を問わず相手を斬る。
/// </summary>
public sealed class AwakenBladeSettings : IValidatable {

    /// <summary>
    /// 一閃のダメージを取得または設定する。
    /// </summary>
    public float Damage { get; set; } = 1500.0f;
    /// <summary>
    /// 一閃の後、ゲージが満タンに戻るまでの秒数を取得または設定する。
    /// </summary>
    public float RechargeSeconds { get; set; } = 14.0f;
    /// <summary>
    /// 刃を構えるClipを取得または設定する。
    /// </summary>
    public string StanceClip { get; set; } = string.Empty;
    /// <summary>
    /// 構える秒数を取得または設定する。
    /// </summary>
    public float StanceSeconds { get; set; } = 0.5f;
    /// <summary>
    /// 振り下ろすClipを取得または設定する。
    /// </summary>
    public string SlashClip { get; set; } = string.Empty;
    /// <summary>
    /// 斬るClipの中で刃を振り切る時刻（Clip内の秒数）を取得または設定する。振り切った所で白黒の画面効果と斬撃の波を出す。
    /// </summary>
    public float HitSeconds { get; set; } = 0.2f;
    /// <summary>
    /// 斬るClipの中で、腕を掲げ終えて振り下ろし始める時刻（Clip内の秒数）を取得または設定する。
    /// </summary>
    public float RaiseClipSeconds { get; set; }
    /// <summary>
    /// 腕を掲げる所（斬るClipの0〜raiseClipSeconds）にかける秒数を取得または設定する。ゆっくり掲げてから等速で一気に振り下ろす。
    /// </summary>
    public float RaiseSeconds { get; set; }
    /// <summary>
    /// 腕を掲げる間の斬るClipの再生速度を取得する。
    /// </summary>
    public float RaiseSpeed => RaiseClipSeconds / RaiseSeconds;
    /// <summary>
    /// 一閃を始めてから振り切るまでの秒数（構え＋掲げる＋振り下ろす）を取得する。
    /// </summary>
    public float SwingSeconds => StanceSeconds + RaiseSeconds + (HitSeconds - RaiseClipSeconds);
    /// <summary>
    /// ダメージが入った後、操作を戻すまでの秒数を取得または設定する。
    /// </summary>
    public float RecoverSeconds { get; set; } = 0.6f;
    /// <summary>
    /// 刃の根元の骨（手）を取得または設定する。
    /// </summary>
    public string HandBone { get; set; } = string.Empty;
    /// <summary>
    /// 刃の向きを決める指の骨を取得または設定する。
    /// </summary>
    public string FingerBone { get; set; } = string.Empty;
    /// <summary>
    /// 刃の向きを安定させる前腕の骨を取得または設定する。
    /// </summary>
    public string ForearmBone { get; set; } = string.Empty;
    /// <summary>
    /// 光の刃を形作る粒子の一覧を取得または設定する。1つの粒子は128粒までなので、螺旋・芯・鍔を別々の粒子にして重ねる。
    /// </summary>
    public List<AwakenBladePart> BladeParts { get; set; } = [];
    /// <summary>
    /// 斬った瞬間の画面効果のPathを取得または設定する。
    /// </summary>
    public string ScreenEffect { get; set; } = string.Empty;
    /// <summary>
    /// 斬った瞬間の音を取得または設定する。空なら再生しない。
    /// </summary>
    public string Sound { get; set; } = string.Empty;
    /// <summary>
    /// 演出の中の一閃の線の左右の幅の半分（m）を取得または設定する。敵の体の半径を足した距離までを線の上とみなす。
    /// </summary>
    public float HalfWidth { get; set; } = 3.0f;
    /// <summary>
    /// 戦闘中の一閃で画面に出る切れ目の角度（度、0が水平で正が右上がり）を取得または設定する。画面効果の角度と同じ値にする。
    /// </summary>
    public float CutAngle { get; set; }
    /// <summary>
    /// 戦闘中の一閃で画面に出る切れ目の太さの半分を、画面の高さを1とした値で取得または設定する。画面効果の最も太い時と同じ値にする。
    /// </summary>
    public float CutHalfWidth { get; set; }
    /// <summary>
    /// 当たった敵の狙い位置に出す衝撃波（Effekseer）のPathを取得または設定する。
    /// </summary>
    public string ImpactEffect { get; set; } = string.Empty;
    /// <summary>
    /// 当たった所に出す衝撃波の拡大率を取得または設定する。
    /// </summary>
    public float ImpactScale { get; set; } = 1.0f;
    /// <summary>
    /// ゲージが満タンで振れる間、プレイヤーの周りを飛び続ける妖精の粒子のPathを取得または設定する（{Element}は属性）。最初の覚醒の時と同じもの。
    /// </summary>
    public string ReadyEffect { get; set; } = string.Empty;
    /// <summary>
    /// 満タンの妖精を出す高さ（足元から、m）を取得または設定する。
    /// </summary>
    public float ReadyHeight { get; set; } = 0.9f;
    /// <summary>
    /// 戦闘中の一閃で、白黒になった瞬間に時間を止めるWorldTimeのLayer名を取得または設定する。
    /// </summary>
    public string TimeStopLayer { get; set; } = "awakenBlade";
    /// <summary>
    /// 時間停止の保持と復帰に使う実時間を取得または設定する。
    /// </summary>
    public TimeStopTiming TimeStopTiming { get; set; } = new();
    /// <summary>
    /// 通常戦闘でゲージが満タンになった時の効果音を取得または設定する。
    /// </summary>
    public string ReadySound { get; set; } = string.Empty;
    /// <summary>
    /// 一閃の構えに入る音を取得または設定する。
    /// </summary>
    public string StanceSound { get; set; } = string.Empty;
    /// <summary>
    /// 時間を止めない時間のグループ（プレイヤーなど）を取得または設定する。
    /// </summary>
    public List<string> TimeStopExemptGroups { get; set; } = [];
    /// <summary>
    /// 戦闘中の一閃が当たった瞬間の画面の揺れの強さを取得または設定する。
    /// </summary>
    public float HitShake { get; set; }
    /// <summary>
    /// 戦闘中の一閃が当たった瞬間のコントローラーの振動の強さ（0〜1）を取得または設定する。
    /// </summary>
    public float HitRumble { get; set; }
    /// <summary>
    /// 当たった瞬間の揺れと振動を続ける秒数を取得または設定する。
    /// </summary>
    public float HitShakeSeconds { get; set; } = 0.5f;

    /// <summary>
    /// 設定を読んで検証する。
    /// </summary>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="path">設定のPath</param>
    /// <returns>読んだ設定</returns>
    public static AwakenBladeSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "AwakenBlade.settings");
        AwakenBladeSettings settings = DataSerializer.Load<AwakenBladeSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Number(Damage, path + ".damage", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(RechargeSeconds, path + ".rechargeSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(StanceClip, path + ".stanceClip");
        SettingsValidation.Text(SlashClip, path + ".slashClip");
        SettingsValidation.Number(StanceSeconds, path + ".stanceSeconds", 0.0f);
        SettingsValidation.Number(HitSeconds, path + ".hitSeconds", 0.0f);
        SettingsValidation.Number(RaiseClipSeconds, path + ".raiseClipSeconds", 0.0f, HitSeconds);
        SettingsValidation.Number(RaiseSeconds, path + ".raiseSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(RecoverSeconds, path + ".recoverSeconds", 0.0f);
        SettingsValidation.Text(HandBone, path + ".handBone");
        SettingsValidation.Text(FingerBone, path + ".fingerBone");
        SettingsValidation.Text(ForearmBone, path + ".forearmBone");
        SettingsValidation.Require(BladeParts.Count > 0, path + ".bladeParts", "刃の粒子を1つ以上指定してください。");
        for (int index = 0; index < BladeParts.Count; ++index) {

            BladeParts[index].Validate($"{path}.bladeParts[{index}]");

        }

        SettingsValidation.Text(ScreenEffect, path + ".screenEffect");
        SettingsValidation.Require(Sound is not null && (Sound.Length == 0 || !string.IsNullOrWhiteSpace(Sound)),
            path + ".sound", "空にするか、音の識別子を指定してください。");
        SettingsValidation.Number(HalfWidth, path + ".halfWidth", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(CutAngle, path + ".cutAngle", -180.0f, 180.0f);
        SettingsValidation.Number(CutHalfWidth, path + ".cutHalfWidth", 0.0f, 0.5f);
        SettingsValidation.Text(ImpactEffect, path + ".impactEffect");
        SettingsValidation.Number(ImpactScale, path + ".impactScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(ReadyEffect, path + ".readyEffect");
        SettingsValidation.Number(ReadyHeight, path + ".readyHeight");
        SettingsValidation.Text(TimeStopLayer, path + ".timeStopLayer");
        SettingsValidation.Part(TimeStopTiming, path + ".timeStopTiming");
        SettingsValidation.NotNull(ReadySound, path + ".readySound", "効果音の識別子を指定してください。");
        SettingsValidation.NotNull(StanceSound, path + ".stanceSound", "効果音の識別子を指定してください。");
        SettingsValidation.Number(HitShake, path + ".hitShake", 0.0f);
        SettingsValidation.Number(HitRumble, path + ".hitRumble", 0.0f, 1.0f);
        SettingsValidation.Number(HitShakeSeconds, path + ".hitShakeSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
