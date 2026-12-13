using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 剣の刀身に沿って出す炎の設定。刃の位置は、Takeごと・Frameごとに書き出した「握りの骨からの刃の根元と先の相対位置」から求める。
/// </summary>
public sealed class BladeFlameSettings : IValidatable {

    /// <summary>
    /// 刃の位置の表（BladeTrack）のPathを取得または設定する。
    /// </summary>
    public string Track { get; set; } = string.Empty;
    /// <summary>
    /// 握りの骨の名前を取得または設定する。
    /// </summary>
    public string Bone { get; set; } = string.Empty;
    /// <summary>
    /// 刃に沿って置く炎のEffectのPathを取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 刃の根元から先までに置く点の数を取得または設定する。
    /// </summary>
    public int Points { get; set; } = 5;
    /// <summary>
    /// 同じ点で次の炎を置くまでに刃が動く距離（m）を取得または設定する。
    /// </summary>
    public float Spacing { get; set; } = 0.35f;
    /// <summary>
    /// 炎の拡大率を取得または設定する。刃の先ほど大きくする時の先の倍率はtipScale。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// 刃の先の炎の拡大率（根元の何倍か）を取得または設定する。
    /// </summary>
    public float TipScale { get; set; } = 1.6f;

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(Track, path + ".track");
        SettingsValidation.Text(Bone, path + ".bone");
        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Require(Points is >= 2 and <= 16, path + ".points", "2〜16を指定してください。");
        SettingsValidation.Number(Spacing, path + ".spacing", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(TipScale, path + ".tipScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}

/// <summary>
/// Takeごと・Frameごとの、握りの骨から見た刃の根元と先の相対位置（右・上・前、m）。剣が見えないFrameはnull。
/// </summary>
public sealed class BladeTrack {

    /// <summary>
    /// 表のFrameの間隔（毎秒のFrame数）を取得または設定する。
    /// </summary>
    public float FrameRate { get; set; } = 30.0f;
    /// <summary>
    /// Take名ごとの、Frameごとの[根元の右・上・前, 先の右・上・前]を取得または設定する。
    /// </summary>
    public Dictionary<string, List<float[]?>> Clips { get; set; } = [];

}
