namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 正式FBXの変形後メッシュから測った、Clipごとの床までの距離を保持する。
/// </summary>
public sealed class DragonContactCurve {

    /// <summary>
    /// 1秒あたりのサンプル数を取得または設定する。
    /// </summary>
    public float SampleRate { get; set; }
    /// <summary>
    /// Model原点から支持面までの距離をFrame順に取得または設定する。
    /// </summary>
    public List<float> Heights { get; set; } = [];

    /// <summary>
    /// サンプル数・距離・時間の有限性を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(SampleRate, path + ".sampleRate", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(Heights, path + ".heights", "接地高さの一覧を指定してください。");
        SettingsValidation.Require(Heights.Count > 1 && Heights.All(value => float.IsFinite(value) && value > 0.0f),
            path + ".heights", "正の有限の接地高さを2個以上指定してください。");

    }
    /// <summary>
    /// 隣り合う実測値を補間して、指定時刻の接地高さを求める。
    /// </summary>
    /// <param name="seconds">Clip内の秒数</param>
    /// <returns>Sceneの拡大率を掛ける前の接地高さ</returns>
    internal float Sample(float seconds) {

        float frame = Math.Clamp(seconds * SampleRate, 0.0f, Heights.Count - 1);
        int left = (int)frame;
        return float.Lerp(Heights[left], Heights[Math.Min(left + 1, Heights.Count - 1)], frame - left);

    }

}
