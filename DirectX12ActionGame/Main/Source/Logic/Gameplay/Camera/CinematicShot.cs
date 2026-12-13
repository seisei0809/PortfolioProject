using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の1つのショット。開始から終了までの間、視点と注視点を始点から終点へ滑らかに動かし、画角と揺れを付ける。
/// 前のショットとの間は切り替え（カット）でつなぐ。
/// </summary>
public sealed class CinematicShot : IValidatable {

    /// <summary>
    /// 演出の開始からの開始秒数を取得する。
    /// </summary>
    public float Start { get; set; }
    /// <summary>
    /// 演出の開始からの終了秒数を取得する。
    /// </summary>
    public float End { get; set; }
    /// <summary>
    /// 開始時の視点を取得する。
    /// </summary>
    public CinematicShotPoint EyeFrom { get; set; } = new();
    /// <summary>
    /// 終了時の視点を取得する。
    /// </summary>
    public CinematicShotPoint EyeTo { get; set; } = new();
    /// <summary>
    /// 開始時の注視点を取得する。
    /// </summary>
    public CinematicShotPoint LookFrom { get; set; } = new();
    /// <summary>
    /// 終了時の注視点を取得する。
    /// </summary>
    public CinematicShotPoint LookTo { get; set; } = new();
    /// <summary>
    /// 視点が始点と終点の間で通る点の並びを取得する。空なら直線で動く。あれば始点・通る点・終点を滑らかな曲線（Catmull-Rom）でつなぐ。
    /// </summary>
    public List<CinematicShotPoint> EyePath { get; set; } = [];
    /// <summary>
    /// 注視点が始点と終点の間で通る点の並びを取得する。空なら直線で動く。
    /// </summary>
    public List<CinematicShotPoint> LookPath { get; set; } = [];
    /// <summary>
    /// 開始時の縦画角（度）を取得する。
    /// </summary>
    public float FieldOfViewFrom { get; set; } = 50.0f;
    /// <summary>
    /// 終了時の縦画角（度）を取得する。
    /// </summary>
    public float FieldOfViewTo { get; set; } = 50.0f;
    /// <summary>
    /// 揺れの最大振幅（m）を取得する。0なら揺らさない。
    /// </summary>
    public float ShakeAmplitude { get; set; }
    /// <summary>
    /// 揺れの区間末尾の振幅を取得または設定する。0なら区間の終端へ向けて減衰する。
    /// </summary>
    public float ShakeEndAmplitude { get; set; }
    /// <summary>
    /// 入力待ちで時計が止まった間に追加で寄る距離を取得または設定する。
    /// </summary>
    public float HoldPushDistance { get; set; }
    /// <summary>
    /// 入力待ちの追加の寄りに使う実時間を取得または設定する。
    /// </summary>
    public float HoldPushSeconds { get; set; } = 3.0f;
    /// <summary>
    /// 揺れの速さ（Hz）を取得する。
    /// </summary>
    public float ShakeFrequency { get; set; } = 18.0f;
    /// <summary>
    /// ショットの開始から揺れ始めるまでの秒数を取得する。
    /// </summary>
    public float ShakeDelay { get; set; }
    /// <summary>
    /// 揺れが最大から0へ弱まるまでの秒数を取得する。
    /// </summary>
    public float ShakeSeconds { get; set; } = 0.5f;
    /// <summary>
    /// 始点から終点へ動かす速さの変化を取得する。
    /// </summary>
    public CinematicEase Ease { get; set; } = CinematicEase.Smooth;
    /// <summary>
    /// 注視点の大きさを保ったまま画角だけを変えるか（ドリーズーム）を取得する。
    /// trueなら視点は注視点からの向きだけを使い、距離は画角から決める。画角を狭めると背景が迫って見える。
    /// </summary>
    public bool DollyZoom { get; set; }

    /// <summary>
    /// 時刻の順序・点・画角・揺れの値を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Start, path + ".start");
        SettingsValidation.Require(float.IsFinite(End) && End > Start, path + ".end", "開始より後の有限値を指定してください。");
        SettingsValidation.Part(EyeFrom, path + ".eyeFrom");
        SettingsValidation.Part(EyeTo, path + ".eyeTo");
        SettingsValidation.Part(LookFrom, path + ".lookFrom");
        SettingsValidation.Part(LookTo, path + ".lookTo");
        for (int i = 0; i < EyePath.Count; i++) {

            SettingsValidation.Part(EyePath[i], $"{path}.eyePath[{i}]");

        }

        for (int i = 0; i < LookPath.Count; i++) {

            SettingsValidation.Part(LookPath[i], $"{path}.lookPath[{i}]");

        }

        SettingsValidation.Number(FieldOfViewFrom, path + ".fieldOfViewFrom", 1, 170);
        SettingsValidation.Number(FieldOfViewTo, path + ".fieldOfViewTo", 1, 170);
        SettingsValidation.Number(ShakeAmplitude, path + ".shakeAmplitude");
        SettingsValidation.Number(ShakeEndAmplitude, path + ".shakeEndAmplitude");
        SettingsValidation.Number(HoldPushDistance, path + ".holdPushDistance");
        SettingsValidation.Number(HoldPushSeconds, path + ".holdPushSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ShakeFrequency, path + ".shakeFrequency");
        SettingsValidation.Number(ShakeDelay, path + ".shakeDelay");
        SettingsValidation.Require(float.IsFinite(ShakeSeconds) && ShakeSeconds > 0.0f, path + ".shakeSeconds", "0より大きい有限値を指定してください。");

    }

}
