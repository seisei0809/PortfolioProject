using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPゲージの下のBreakゲージ。崩れている間は点滅させる。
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
    /// Breakの現在値と最大値を表示する文字の参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? valueText = null;
    /// <summary>
    /// ゲージの全幅（UIの基準解像度でのPixel）を保持する。
    /// </summary>
    [SerializeField]
    private float barWidth = 320.0f;
    /// <summary>
    /// 崩れている間の点滅の速さ（1秒あたりの回数）を保持する。
    /// </summary>
    [SerializeField]
    private float blinkHertz = 4.0f;

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private BreakBound? _bound;
    /// <summary>
    /// 点滅の経過秒数を保持する。
    /// </summary>
    private float _time;

    /// <summary>
    /// 表示部品を解決する。
    /// </summary>
    internal override void OnStart() {

        SpriteRenderer backSprite = Require<SpriteRenderer>(back, nameof(back));
        SpriteRenderer fillSprite = Require<SpriteRenderer>(fill, nameof(fill));
        TextRenderer valueLabel = Require<TextRenderer>(valueText, nameof(valueText));
        valueLabel.Position = backSprite.Position + backSprite.Size * 0.5f - new Vector2(0, valueLabel.FontSize * 0.5f);
        SettingsValidation.Require(!(barWidth <= 0.0f) && !(blinkHertz <= 0.0f), "BossBreakHud", "positive barWidth and blinkHertz required");
        _bound = new BreakBound { Back = backSprite, Fill = fillSprite, Value = valueLabel };

    }
    /// <summary>
    /// Breakの量を幅へ反映し、崩れている間は点滅させる。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        _time += deltaSeconds;
        if (_bound is not { } bound) {

            return;

        }

        bound.Back.Visible = status.Visible;
        bound.Fill.Visible = status.Visible;
        bound.Value.Visible = status.Visible;
        // 表示だけを切り上げ、蓄積量の実値は変更しない。
        bound.Value.Text = $"{MathF.Ceiling(status.BreakCurrent):0} / {MathF.Ceiling(status.BreakMaximum):0}";
        bound.Fill.Size = new Vector2(barWidth * Math.Clamp(status.BreakRatio, 0.0f, 1.0f), bound.Fill.Size.Y);
        float alpha = status.Broken ? 0.55f + 0.45f * MathF.Sin(_time * blinkHertz * MathF.PI * 2.0f) : 1.0f;
        bound.Fill.Color = new Vector4(1.0f, status.Broken ? 1.0f : 0.7f, status.Broken ? 0.3f : 0.1f, alpha);

    }

    /// <summary>
    /// OnStart時に解決したBreakの表示部品をまとめる。
    /// </summary>
    private sealed class BreakBound {

        /// <summary>
        /// ゲージの背景を取得する。
        /// </summary>
        internal required SpriteRenderer Back { get; init; }
        /// <summary>
        /// Breakの量を描く塗りを取得する。
        /// </summary>
        internal required SpriteRenderer Fill { get; init; }
        /// <summary>
        /// 現在値と最大値を表示する文字を取得する。
        /// </summary>
        internal required TextRenderer Value { get; init; }

    }

}
