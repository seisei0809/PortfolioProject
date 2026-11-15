using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出のカメラの視点または注視点の1点。基準（World / プレイヤー / ボス）と、その基準の右・上・正面へのずれを保持する。
/// </summary>
public sealed class CinematicShotPoint : IValidatable {

    /// <summary>
    /// 座標の基準を取得する。
    /// </summary>
    public CinematicAnchor Anchor { get; set; } = CinematicAnchor.World;
    /// <summary>
    /// PlayerまたはBossの基準を骨へ置き換える場合の骨名を取得または設定する。空なら通常の基準を使う。
    /// </summary>
    public string Bone { get; set; } = string.Empty;
    /// <summary>
    /// 基準からのずれ（m、右・上・正面。Worldの時はX・Y・Z）を取得する。
    /// </summary>
    public float[] Offset { get; set; } = [];

    /// <summary>
    /// 基準とずれの値を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(Enum.IsDefined(Anchor), path + ".anchor", "world / player / boss / frame / center / bossAim / playerAimのどれかを指定してください。");
        SettingsValidation.Require(Bone is not null && (Bone.Length == 0 || Anchor is CinematicAnchor.Player or CinematicAnchor.Boss),
            path + ".bone", "骨を指定する場合は基準をPlayerかBossにしてください。");
        SettingsValidation.Require(Offset is { Length: 3 } && Offset.All(float.IsFinite), path + ".offset", "有限の数値を3個指定してください。");

    }

}
