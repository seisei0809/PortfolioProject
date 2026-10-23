namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 端へ退いて放つ斬撃の跳躍と表示。発射時刻・飛距離・幅・寿命・威力はTimelineのwave判定が正本。
/// </summary>
public sealed class BossFlyingSlashSettings {

    /// <summary>
    /// 踏み切りのTimelineを取得または設定する。
    /// </summary>
    public string WindupTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 端へ飛ぶ秒数を取得または設定する。
    /// </summary>
    public float FlightSeconds { get; set; }
    /// <summary>
    /// 放物線の頂点の高さを取得または設定する。
    /// </summary>
    public float ApexHeight { get; set; }
    /// <summary>
    /// 闘技場の壁から内側に着地する余白を取得または設定する。
    /// </summary>
    public float EdgeMargin { get; set; }
    /// <summary>
    /// 反応時間を確保するための、この技専用の再生速度を取得または設定する。
    /// </summary>
    public float AnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 飛ぶ斬撃のEffectを取得または設定する。
    /// </summary>
    public string WaveEffect { get; set; } = string.Empty;
    /// <summary>
    /// 飛ぶ斬撃の素材全体へ掛ける拡大率を取得または設定する。
    /// </summary>
    public float WaveScale { get; set; } = 1.0f;
    /// <summary>
    /// 素材を等速で再生した時の秒数を取得または設定する。飛行の寿命に合わせて終了フェードまで再生する。
    /// </summary>
    public float WaveEffectSeconds { get; set; }
    /// <summary>
    /// 足元から斬撃の表示中心までの高さを取得または設定する。
    /// </summary>
    public float VisualHeight { get; set; }
    /// <summary>
    /// 跳躍と表示の設定を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        SettingsValidation.Text(WindupTimeline, path + ".windupTimeline");
        SettingsValidation.Text(WaveEffect, path + ".waveEffect");
        SettingsValidation.Number(WaveScale, path + ".waveScale", inclusiveMinimum: false);
        SettingsValidation.Number(WaveEffectSeconds, path + ".waveEffectSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(FlightSeconds, path + ".flightSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(ApexHeight, path + ".apexHeight", inclusiveMinimum: false);
        SettingsValidation.Number(EdgeMargin, path + ".edgeMargin", inclusiveMinimum: false);
        SettingsValidation.Number(AnimationSpeed, path + ".animationSpeed", inclusiveMinimum: false);
        SettingsValidation.Number(VisualHeight, path + ".visualHeight", inclusiveMinimum: false);

    }

}
