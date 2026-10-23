using Seisei3DActionGame.Gameplay;
using System.Diagnostics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Debugging;

/// <summary>
/// ゲーム側の更新回数と実時間から平均FPSを求め、一定間隔で画面へ表示する。
/// </summary>
[SceneComponent("FpsHud")]
public sealed class FpsHud : Component {

    /// <summary>
    /// FPS表示を更新する実時間の間隔を保持する。
    /// </summary>
    [SerializeField]
    private float intervalSeconds = 1.0f;

    /// <summary>
    /// 同じObjectの文字表示を保持する。
    /// </summary>
    private TextRenderer? _text;
    /// <summary>
    /// 現在の計測区間の開始Timestampを保持する。
    /// </summary>
    private long _sampleStarted;
    /// <summary>
    /// 現在の計測区間で進んだ描画フレーム数を保持する。
    /// </summary>
    private int _frameCount;

    /// <summary>
    /// 表示先と更新間隔を検証し、最初の計測を開始する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Number(intervalSeconds, "FpsHud.intervalSeconds", 0.0f, inclusiveMinimum: false);

        _text = GameObject.RequireComponent<TextRenderer>("FpsHud requires TextRenderer on the same GameObject.");
        ResetSample();

    }
    /// <summary>
    /// 1描画フレームにつき1回集計し、区間のフレーム数を実測秒数で割って表示する。
    /// </summary>
    /// <param name="deltaSeconds">ゲーム更新時間。上限補正や減速を含むためFPS計算には使用しない。</param>
    public override void LateUpdate(float deltaSeconds) {

        long now = Stopwatch.GetTimestamp();
        ++_frameCount;
        double elapsed = Stopwatch.GetElapsedTime(_sampleStarted, now).TotalSeconds;
        if (_text is null || elapsed < intervalSeconds) {

            return;

        }

        // ゲーム用deltaTimeではなく実時間を使い、低FPSや時間減速でも表示値を水増ししない。
        _text.Text = $"FPS: {_frameCount / elapsed:F1}";
        _sampleStarted = now;
        _frameCount = 0;

    }

    /// <summary>
    /// 部品の無効化・再有効化で古い計測区間を持ち越さない。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        ResetSample();

    }

    /// <summary>
    /// 区間の開始時刻とカウンターを初期化する。
    /// </summary>
    private void ResetSample() {

        _sampleStarted = Stopwatch.GetTimestamp();
        _frameCount = 0;
        if (_text is not null) {

            _text.Text = "FPS: --";

        }

    }

}
