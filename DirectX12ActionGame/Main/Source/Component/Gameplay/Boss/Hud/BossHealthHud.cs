using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 画面上部中央のボス名とHPゲージ。今の形態のHPだけを表示し、区切りを越えると満タンから減り直す。バリア中はゲージの色を変える。
/// </summary>
[SceneComponent("BossHealthHud")]
public sealed class BossHealthHud : BossHudPart {

    /// <summary>
    /// ボス名を表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? nameText = null;
    /// <summary>
    /// ゲージの背景のSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? back = null;
    /// <summary>
    /// HPの量を示すSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fill = null;
    /// <summary>
    /// HPの現在値と最大値を表示する文字の参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? valueText = null;
    /// <summary>
    /// ゲージの全幅（UIの基準解像度でのPixel）を保持する。
    /// </summary>
    [SerializeField]
    private float barWidth = 640.0f;
    /// <summary>
    /// 通常時のゲージの色を保持する。
    /// </summary>
    [SerializeField]
    private float[] normalColor = [0.85f, 0.15f, 0.1f, 1.0f];
    /// <summary>
    /// バリア中のゲージの色を保持する。
    /// </summary>
    [SerializeField]
    private float[] barrierColor = [0.3f, 0.8f, 1.0f, 1.0f];

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private HealthBound? _bound;

    /// <summary>
    /// 表示部品を解決し、設定の値を検証する。
    /// </summary>
    internal override void OnStart() {

        TextRenderer nameLabel = Require<TextRenderer>(nameText, nameof(nameText));
        SpriteRenderer backSprite = Require<SpriteRenderer>(back, nameof(back));
        SpriteRenderer fillSprite = Require<SpriteRenderer>(fill, nameof(fill));
        TextRenderer valueLabel = Require<TextRenderer>(valueText, nameof(valueText));
        valueLabel.Position = backSprite.Position + backSprite.Size * 0.5f - new Vector2(0, valueLabel.FontSize * 0.5f);
        SettingsValidation.Require(!(barWidth <= 0.0f), "BossHealthHud.barWidth", "positive barWidth required");
        SettingsValidation.Require(normalColor.Length == 4, "BossHealthHud.normalColor", "RGBA required");
        SettingsValidation.Require(barrierColor.Length == 4, "BossHealthHud.barrierColor", "RGBA required");

        _bound = new HealthBound { Name = nameLabel, Back = backSprite, Fill = fillSprite, Value = valueLabel };

    }
    /// <summary>
    /// 表示の可否、今の形態のHPの幅、バリアの色、ボス名を更新する。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        bound.Name.Text = status.Visible ? status.Name : string.Empty;
        bound.Back.Visible = status.Visible;
        bound.Fill.Visible = status.Visible;
        bound.Value.Visible = status.Visible;
        // 表示だけを切り上げ、HPの実値は変更しない。
        bound.Value.Text = $"{MathF.Ceiling(status.HealthCurrent):0} / {MathF.Ceiling(status.HealthMaximum):0}";
        float[] color = status.Barrier ? barrierColor : normalColor;
        bound.Fill.Color = new Vector4(color[0], color[1], color[2], color[3]);
        bound.Fill.Size = new Vector2(barWidth * Math.Clamp(status.HealthRatio, 0.0f, 1.0f), bound.Fill.Size.Y);

    }

    /// <summary>
    /// OnStart時に解決したHPの表示部品をまとめる。
    /// </summary>
    private sealed class HealthBound {

        /// <summary>
        /// ボス名を表示する文字を取得する。
        /// </summary>
        internal required TextRenderer Name { get; init; }
        /// <summary>
        /// HPゲージの背景を取得する。
        /// </summary>
        internal required SpriteRenderer Back { get; init; }
        /// <summary>
        /// HPの量を描く塗りを取得する。
        /// </summary>
        internal required SpriteRenderer Fill { get; init; }
        /// <summary>
        /// 現在値と最大値を表示する文字を取得する。
        /// </summary>
        internal required TextRenderer Value { get; init; }

    }

}
