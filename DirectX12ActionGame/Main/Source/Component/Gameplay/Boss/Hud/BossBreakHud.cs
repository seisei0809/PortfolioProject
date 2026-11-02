using Seisei3DActionGame.UI;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPゲージの下に置く細い金の線のBreakゲージ。崩れている間は点滅させ、溜まり切った瞬間は一瞬明るくする。数値は出さない。
/// </summary>
[SceneComponent("BossBreakHud")]
public sealed class BossBreakHud : BossHudPart {

    /// <summary>
    /// ゲージの背景のSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? back = null;
    /// <summary>
    /// Breakの量を示すSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fill = null;
    /// <summary>
    /// 崩れている間の点滅の速さ（1秒あたりの回数）を保持する。
    /// </summary>
    [SerializeField]
    private float blinkHertz = 4.0f;
    /// <summary>
    /// 通常時の線の色（RGBA）を保持する。
    /// </summary>
    [SerializeField]
    private float[] color = [1.0f, 0.75f, 0.25f, 1.0f];
    /// <summary>
    /// 溜まり切った瞬間に明るくする色（RGBA）を保持する。
    /// </summary>
    [SerializeField]
    private float[] flashColor = [1.0f, 1.0f, 0.85f, 1.0f];
    /// <summary>
    /// 溜まり切った瞬間に明るくしている秒数を保持する。
    /// </summary>
    [SerializeField]
    private float flashSeconds = 0.3f;

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private BossBreakHudBindings? _bound;
    /// <summary>
    /// 点滅の経過秒数を保持する。
    /// </summary>
    private float _time;
    /// <summary>
    /// 明るくする残りの秒数を保持する。
    /// </summary>
    private float _flashRemaining;
    /// <summary>
    /// 直前のFrameで溜まり切っていたかを保持する。溜まり切った瞬間を検出するために使う。
    /// </summary>
    private bool _wasFull;

    /// <summary>
    /// 表示部品と色を解決し、設定を検証する。
    /// </summary>
    internal override void OnStart() {

        SpriteRenderer backSprite = Require<SpriteRenderer>(back, nameof(back));
        SpriteRenderer fillSprite = Require<SpriteRenderer>(fill, nameof(fill));
        SettingsValidation.Require(!(blinkHertz <= 0.0f), "BossBreakHud",
            "blinkHertzには正の値を指定してください。");
        SettingsValidation.Require(color.Length == 4 && flashColor.Length == 4, "BossBreakHud", "colorとflashColorにRGBAを指定してください。");
        SettingsValidation.Number(flashSeconds, "BossBreakHud.flashSeconds", 0.0f);
        _bound = new BossBreakHudBindings { Back = backSprite, Fill = fillSprite };

    }
    /// <summary>
    /// Breakの量を幅へ反映し、崩れている間は点滅させ、溜まり切った瞬間は短く明るくする。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        _time += deltaSeconds;
        if (_bound is not { } bound) {

            return;

        }

        bound.Back.Visible = status.Visible && status.HasBreakGauge;
        bound.Fill.Visible = status.Visible && status.HasBreakGauge && status.BreakRatio > 0.0f;
        float ratio = Math.Clamp(status.BreakRatio, 0.0f, 1.0f);
        GaugeLayout.SetRatio(bound.Fill, ratio);
        // 溜まり切った瞬間だけ明るさの計時を始める。
        bool full = ratio >= 1.0f;
        if (full && !_wasFull) {

            _flashRemaining = flashSeconds;

        }
        _wasFull = full;
        _flashRemaining = MathF.Max(0.0f, _flashRemaining - deltaSeconds);
        float flash = flashSeconds > 0.0f ? _flashRemaining / flashSeconds : 0.0f;
        float alpha = status.Broken ? 0.55f + 0.45f * MathF.Sin(_time * blinkHertz * MathF.PI * 2.0f) : color[3];
        bound.Fill.Color = new Vector4(
            color[0] + (flashColor[0] - color[0]) * flash,
            color[1] + (flashColor[1] - color[1]) * flash,
            color[2] + (flashColor[2] - color[2]) * flash,
            alpha);

    }

}
