using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の台本で、決めた時刻から妖精の光を何発も撃ち出す合図。発射点（例：プレイヤーの手）から目標（例：魔王の剣や顔）へ、
/// 一発ずつ少しずつ違う弧を描いて飛ばし、届いた所で命中のエフェクトを出す。攻めにも、刃を受け止める守りにも使う。
/// </summary>
public sealed class CinematicVolleyCue : IValidatable {

    /// <summary>
    /// 最初の一発を撃つ時刻（演出の開始からの秒数）を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 一発の光のPath（粒子の.jsonか.efkefc）を取得または設定する。{Element}はプレイヤーの今の属性に置き換える。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 発射点の基準を取得または設定する。
    /// </summary>
    public CinematicCueAnchor FromAnchor { get; set; } = CinematicCueAnchor.PlayerAim;
    /// <summary>
    /// 発射点を骨にする時の骨の名前を取得または設定する。
    /// </summary>
    public string FromBone { get; set; } = string.Empty;
    /// <summary>
    /// 発射点の基準からのずれ（右・上・正面）を取得または設定する。
    /// </summary>
    public float[] FromOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 目標の基準を取得または設定する。飛んでいる間も目標の今の位置へ向かう。
    /// </summary>
    public CinematicCueAnchor ToAnchor { get; set; } = CinematicCueAnchor.DragonAim;
    /// <summary>
    /// 目標を骨にする時の骨の名前を取得または設定する。
    /// </summary>
    public string ToBone { get; set; } = string.Empty;
    /// <summary>
    /// 目標の基準からのずれ（右・上・正面）を取得または設定する。
    /// </summary>
    public float[] ToOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 撃つ数を取得または設定する。
    /// </summary>
    public int Count { get; set; } = 1;
    /// <summary>
    /// 一発ごとの間隔（秒）を取得または設定する。
    /// </summary>
    public float Interval { get; set; }
    /// <summary>
    /// 一発が目標へ届くまでの秒数を取得または設定する。
    /// </summary>
    public float TravelSeconds { get; set; } = 0.3f;
    /// <summary>
    /// 弧の膨らみ（m）を取得または設定する。一発ごとに膨らむ向きを黄金角で回す。0なら直線。
    /// </summary>
    public float Curve { get; set; }
    /// <summary>
    /// 一発の光の拡大率を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// 届いた所で出すエフェクト（.efkefcか粒子の.json）のPathを取得または設定する。空なら出さない。
    /// </summary>
    public string ImpactEffect { get; set; } = string.Empty;
    /// <summary>
    /// 届いた所で出すエフェクトの拡大率を取得または設定する。
    /// </summary>
    public float ImpactScale { get; set; } = 1.0f;
    /// <summary>
    /// 届いた所で鳴らす音を取得または設定する。一発ごとに鳴らすので、重なる分は音の設定の間隔でまとまる。空なら鳴らさない。
    /// </summary>
    public string ImpactSound { get; set; } = string.Empty;

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f);
        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Require(Effect.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || Effect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            path + ".effect", "粒子の.jsonか.efkefcを指定してください。");
        foreach ((CinematicCueAnchor anchor, string bone, float[] offset, string name) in new[] { (FromAnchor, FromBone, FromOffset, "from"), (ToAnchor, ToBone, ToOffset, "to") }) {

            SettingsValidation.Require(Enum.IsDefined(anchor), $"{path}.{name}Anchor",
                "world / frame / center / dragon / dragonAim / dragonBone / player / playerAim / playerBoneのどれかを指定してください。");
            SettingsValidation.Require(anchor is not (CinematicCueAnchor.DragonBone or CinematicCueAnchor.PlayerBone) || bone.Length > 0, $"{path}.{name}Bone",
                "骨の名前を指定してください。");
            SettingsValidation.Require(offset is { Length: 3 } && offset.All(float.IsFinite), $"{path}.{name}Offset", "有限の数値を3個指定してください。");

        }

        SettingsValidation.Require(Count is >= 1 and <= 128, path + ".count", "1から128で指定してください。");
        SettingsValidation.Number(Interval, path + ".interval", 0.0f);
        SettingsValidation.Number(TravelSeconds, path + ".travelSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Curve, path + ".curve", 0.0f);
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(ImpactEffect.Length == 0 || ImpactEffect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase)
            || ImpactEffect.EndsWith(".json", StringComparison.OrdinalIgnoreCase), path + ".impactEffect", "空か、.efkefcか粒子の.jsonを指定してください。");
        SettingsValidation.Number(ImpactScale, path + ".impactScale", 0.0f, inclusiveMinimum: false);

    }

}
