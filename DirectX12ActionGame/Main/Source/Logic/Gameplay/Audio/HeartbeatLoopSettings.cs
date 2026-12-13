using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 心音素材の位置に合わせて画面の濃さを決める。
/// </summary>
public sealed class HeartbeatLoopSettings : IValidatable {

    /// <summary>
    /// ループ音の識別子を取得または設定する。
    /// </summary>
    public string Cue { get; set; } = string.Empty;
    /// <summary>
    /// 音源一周の長さを取得または設定する。
    /// </summary>
    public float LengthSeconds { get; set; }
    /// <summary>
    /// 心音ごとの強い打点を素材の先頭からの秒数で取得または設定する。
    /// </summary>
    public List<float> Peaks { get; set; } = [];

    /// <summary>
    /// 音源の長さと打点の順序を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Cue, path + ".cue");
        SettingsValidation.Number(LengthSeconds, path + ".lengthSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(Peaks.Count > 0, path + ".peaks", "音の打点を1つ以上指定してください。");
        float previous = 0.0f;
        foreach (float peak in Peaks) {

            SettingsValidation.Require(float.IsFinite(peak) && peak > previous && peak < LengthSeconds,
                path + ".peaks", "音の打点は素材内の秒数を小さい順に指定してください。");
            previous = peak;

        }

    }
    /// <summary>
    /// 打点の間で透明度を直線的に上げ、打点を通過したフレームだけ最大値を返す。
    /// </summary>
    /// <param name="seconds">今の再生位置</param>
    /// <param name="previous">前回の再生位置</param>
    /// <param name="looping">素材が先頭へ戻った後か</param>
    /// <returns>0から1の強さ</returns>
    internal float Sample(float seconds, float previous, bool looping) {

        int nextIndex = Peaks.FindIndex(peak => peak > seconds);
        if (seconds < previous ? Peaks[^1] > previous || seconds >= Peaks[0] : Peaks.Any(peak => previous < peak && peak <= seconds)) {

            return 1.0f;

        }
        float last = nextIndex switch {
            -1 => Peaks[^1],
            0 => looping ? Peaks[^1] - LengthSeconds : 0.0f,
            _ => Peaks[nextIndex - 1]
        };
        float next = nextIndex >= 0 ? Peaks[nextIndex] : LengthSeconds + Peaks[0];
        return Math.Clamp((seconds - last) / (next - last), 0.0f, 1.0f);

    }

}
