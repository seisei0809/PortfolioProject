using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーの表示情報を読み、HPとスタミナの残量バーと中央の数値を更新する。
/// </summary>
[SceneComponent("PlayerVitalsHud")]
public sealed class PlayerVitalsHud : Component {

    /// <summary>
    /// 表示元のプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// HPの残量を描くスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? healthFill = null;
    /// <summary>
    /// スタミナの残量を描くスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? staminaFill = null;
    /// <summary>
    /// 回避1回に必要な残量を示す白線のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? staminaThreshold = null;
    /// <summary>
    /// HPの現在値と最大値を表示する文字の参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? healthText = null;
    /// <summary>
    /// スタミナの現在値と最大値を表示する文字の参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? staminaText = null;

    /// <summary>
    /// Start時に解決した表示元・スプライト・数値表示・満タン時のサイズを保持する。
    /// </summary>
    private VitalsBound? _bound;

    /// <summary>
    /// 表示元とスプライトを解決し、満タン時の幅をSceneから取得する。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = player.RequireComponent<PlayerController>("PlayerVitalsHud.player requires PlayerController.").Status;
        SpriteRenderer health = healthFill.RequireComponent<SpriteRenderer>("PlayerVitalsHud.healthFill requires SpriteRenderer.");
        SpriteRenderer stamina = staminaFill.RequireComponent<SpriteRenderer>("PlayerVitalsHud.staminaFill requires SpriteRenderer.");
        SpriteRenderer threshold = staminaThreshold.RequireComponent<SpriteRenderer>("PlayerVitalsHud.staminaThreshold requires SpriteRenderer.");
        TextRenderer healthLabel = healthText.RequireComponent<TextRenderer>("PlayerVitalsHud.healthText requires TextRenderer.");
        TextRenderer staminaLabel = staminaText.RequireComponent<TextRenderer>("PlayerVitalsHud.staminaText requires TextRenderer.");
        if (ReferenceEquals(health, stamina)) {

            throw new InvalidDataException("PlayerVitalsHud requires separate HP and stamina sprites.");

        }

        VitalsBound bound = new() {
            Player = presenter,
            Health = health,
            Stamina = stamina,
            StaminaThreshold = threshold,
            HealthText = healthLabel,
            StaminaText = staminaLabel,
            HealthSize = health.Size,
            StaminaSize = stamina.Size
        };
        _bound = bound;
        // 減少する塗りの幅ではなく、満タン時の中央へ文字を固定する。
        healthLabel.Position = health.Position + bound.HealthSize * 0.5f - new Vector2(0, healthLabel.FontSize * 0.5f);
        staminaLabel.Position = stamina.Position + bound.StaminaSize * 0.5f - new Vector2(0, staminaLabel.FontSize * 0.5f);
        healthLabel.Visible = false;
        staminaLabel.Visible = false;
        health.Visible = false;
        stamina.Visible = false;
        threshold.Visible = false;

    }
    /// <summary>
    /// 行動更新後の現在値を残量の幅へ反映する。最大値が変わっても割合で表示する。
    /// </summary>
    /// <param name="deltaSeconds">実経過秒</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            bound.Health.Visible = false;
            bound.Stamina.Visible = false;
            bound.StaminaThreshold.Visible = false;
            bound.HealthText.Visible = false;
            bound.StaminaText.Visible = false;
            return;

        }

        PlayerStatusSnapshot status = bound.Player.Snapshot;
        UpdateFill(bound.Health, bound.HealthSize, status.HealthCurrent, status.HealthMaximum);
        UpdateFill(bound.Stamina, bound.StaminaSize, status.StaminaCurrent, status.StaminaMaximum);
        // 回避の実消費量と現在属性の最大値を毎Frame読み、満タン幅の同じ割合へ目印を置く。
        float thresholdRatio = status.StaminaMaximum > 0.0f ? Math.Clamp(status.DodgeStaminaCost / status.StaminaMaximum, 0.0f, 1.0f) : 0.0f;
        SpriteRenderer threshold = bound.StaminaThreshold;
        threshold.Position = bound.Stamina.Position + new Vector2(Math.Clamp(bound.StaminaSize.X * thresholdRatio - threshold.Size.X * 0.5f, 0.0f, Math.Max(0.0f, bound.StaminaSize.X - threshold.Size.X)), 0.0f);
        threshold.Size = new Vector2(threshold.Size.X, bound.StaminaSize.Y);
        threshold.Visible = status.StaminaMaximum > 0.0f && status.DodgeStaminaCost > 0.0f;
        // 表示だけを切り上げ、残量バーと内部の計算は元の実値を使う。
        bound.HealthText.Text = $"{MathF.Ceiling(status.HealthCurrent):0} / {MathF.Ceiling(status.HealthMaximum):0}";
        bound.StaminaText.Text = $"{MathF.Ceiling(status.StaminaCurrent):0} / {MathF.Ceiling(status.StaminaMaximum):0}";
        bound.HealthText.Visible = true;
        bound.StaminaText.Visible = true;

    }
    /// <summary>
    /// 左端と高さを固定したまま残量を幅へ変換し、空のときは描画しない。
    /// </summary>
    /// <param name="fill">残量の表示先</param>
    /// <param name="fullSize">満タン時のサイズ</param>
    /// <param name="current">現在値</param>
    /// <param name="maximum">最大値</param>
    private static void UpdateFill(SpriteRenderer fill, Vector2 fullSize, float current, float maximum) {

        float ratio = maximum > 0.0f ? Math.Clamp(current / maximum, 0.0f, 1.0f) : 0.0f;
        // Sizeは最小幅へ丸められるため、残量0はVisibleで完全に隠す。
        fill.Size = new Vector2(fullSize.X * ratio, fullSize.Y);
        fill.Visible = ratio > 0.0f;

    }

    /// <summary>
    /// Start時に解決した表示部品と満タン時のサイズをまとめる。
    /// </summary>
    private sealed class VitalsBound {

        /// <summary>
        /// 読み取り専用のプレイヤーの表示窓口を取得または設定する。
        /// </summary>
        internal required PlayerStatusPresenter Player { get; init; }
        /// <summary>
        /// HPのスプライトを取得または設定する。
        /// </summary>
        internal required SpriteRenderer Health { get; init; }
        /// <summary>
        /// スタミナのスプライトを取得または設定する。
        /// </summary>
        internal required SpriteRenderer Stamina { get; init; }
        /// <summary>
        /// 回避の必要残量を示す白線のスプライトを取得または設定する。
        /// </summary>
        internal required SpriteRenderer StaminaThreshold { get; init; }
        /// <summary>
        /// HPの数値表示を取得または設定する。
        /// </summary>
        internal required TextRenderer HealthText { get; init; }
        /// <summary>
        /// スタミナの数値表示を取得または設定する。
        /// </summary>
        internal required TextRenderer StaminaText { get; init; }
        /// <summary>
        /// Sceneに設定されたHP満タン時のサイズを取得または設定する。
        /// </summary>
        internal required Vector2 HealthSize { get; init; }
        /// <summary>
        /// Sceneに設定されたスタミナ満タン時のサイズを取得または設定する。
        /// </summary>
        internal required Vector2 StaminaSize { get; init; }

    }

}
