using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の経路（ボス・プレイヤー）の1つの点。時刻・World位置・向きを保持し、前後の点との間は滑らかな曲線で結ぶ。
/// </summary>
public sealed class CinematicPathKey : IValidatable {

    /// <summary>
    /// 演出の開始からの秒数を取得する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// World位置（m）を取得する。
    /// </summary>
    public float[] Position { get; set; } = [];
    /// <summary>
    /// 水平の向き（度、0で+Z）を取得する。
    /// </summary>
    public float Yaw { get; set; }
    /// <summary>
    /// 機首の上下（度、正で頭が下がる）を取得する。
    /// </summary>
    public float Pitch { get; set; }
    /// <summary>
    /// 体の左右の傾き（度）を取得する。
    /// </summary>
    public float Roll { get; set; }
    /// <summary>
    /// 前の点から補間せず、この時刻で瞬間移動するかを取得する。場面の切り替えで画面外へ移す時に使う。
    /// </summary>
    public bool Cut { get; set; }
    /// <summary>
    /// 位置と向きの基準を取得または設定する。種類ごとの意味はCinematicPathAnchorを参照。
    /// </summary>
    public CinematicPathAnchor Anchor { get; set; } = CinematicPathAnchor.World;

    /// <summary>
    /// 時刻・位置・向きが有限の値かを検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time");
        SettingsValidation.Require(Position is { Length: 3 } && Position.All(float.IsFinite), path + ".position", "有限の数値を3個指定してください。");
        SettingsValidation.Finite(Yaw, path + ".yaw");
        SettingsValidation.Finite(Pitch, path + ".pitch");
        SettingsValidation.Finite(Roll, path + ".roll");
        SettingsValidation.Require(Enum.IsDefined(Anchor), path + ".anchor", "world / frame / player / dragon / center / outwardのどれかを指定してください。");

    }

}
