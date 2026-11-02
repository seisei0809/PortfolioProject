using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーのHPを遅れて減る帯付きで、スタミナを回避の必要量の目印付きで表示する。数値と項目名は出さない。
/// </summary>
[SceneComponent("PlayerVitalsHud")]
public sealed class PlayerVitalsHud : Component {

    /// <summary>
    /// HPの本体を描くスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? healthFill = null;
    /// <summary>
    /// HPの遅れて減る帯を描くスプライトの参照を保持する。本体より後ろに置く。
    /// </summary>
    [SerializeField]
    private GameObject? healthTrail = null;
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
    /// 減少してから遅れて帯が縮み始めるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float trailDelaySeconds = 0.5f;
    /// <summary>
    /// 遅れて減る帯が縮む速さ（1秒あたりの最大HPに対する割合）を保持する。
    /// </summary>
    [SerializeField]
    private float trailSpeedPerSecond = 0.6f;
    /// <summary>
    /// 回避に足りない時のスタミナの色の明るさ（元の色に掛ける値、0から1）を保持する。
    /// </summary>
    [SerializeField]
    private float staminaLowDimming = 0.6f;
    /// <summary>
    /// 回避に足りない時の点滅の周期（秒）を保持する。
    /// </summary>
    [SerializeField]
    private float staminaBlinkSeconds = 0.4f;

    /// <summary>
    /// Start時に解決したプレイヤーと、スプライト・帯の計算をまとめる。
    /// </summary>
    private PlayerVitalsHudBindings? _bound;
    /// <summary>
    /// 点滅に使う実時間の経過秒数を保持する。
    /// </summary>
    private float _time;

    /// <summary>
    /// 表示元とスプライトを解決し、満タン時の幅と帯の計算を準備する。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = BattleHudSources.For(Scene).Player.Status;
        SpriteRenderer health = healthFill.RequireComponent<SpriteRenderer>("PlayerVitalsHud.healthFillにはSpriteRendererが必要です。");
        SpriteRenderer trail = healthTrail.RequireComponent<SpriteRenderer>("PlayerVitalsHud.healthTrailにはSpriteRendererが必要です。");
        SpriteRenderer stamina = staminaFill.RequireComponent<SpriteRenderer>("PlayerVitalsHud.staminaFillにはSpriteRendererが必要です。");
        SpriteRenderer threshold = staminaThreshold.RequireComponent<SpriteRenderer>("PlayerVitalsHud.staminaThresholdにはSpriteRendererが必要です。");
        if (ReferenceEquals(health, trail) || ReferenceEquals(health, stamina)) {

            throw new InvalidDataException("PlayerVitalsHudのHP、遅延ゲージ、スタミナにはそれぞれ別のSpriteを指定してください。");

        }
        SettingsValidation.Number(trailDelaySeconds, "PlayerVitalsHud.trailDelaySeconds", 0.0f);
        SettingsValidation.Number(trailSpeedPerSecond, "PlayerVitalsHud.trailSpeedPerSecond", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(staminaLowDimming, "PlayerVitalsHud.staminaLowDimming", 0.0f, 1.0f);
        SettingsValidation.Number(staminaBlinkSeconds, "PlayerVitalsHud.staminaBlinkSeconds", 0.0f, inclusiveMinimum: false);

        _bound = new PlayerVitalsHudBindings {
            Player = presenter,
            Health = health,
            Trail = trail,
            Stamina = stamina,
            StaminaThreshold = threshold,
            StaminaColor = stamina.Color,
            HealthTrail = new TrailingGauge(trailDelaySeconds, trailSpeedPerSecond)
        };
        health.Visible = false;
        trail.Visible = false;
        stamina.Visible = false;
        threshold.Visible = false;

    }
    /// <summary>
    /// 行動更新後の現在値を残量の幅へ反映し、帯を遅れて縮め、回避に足りない時は点滅させる。
    /// </summary>
    /// <param name="deltaSeconds">実経過秒</param>
    public override void LateUpdate(float deltaSeconds) {

        _time += deltaSeconds;
        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            bound.Health.Visible = false;
            bound.Trail.Visible = false;
            bound.Stamina.Visible = false;
            bound.StaminaThreshold.Visible = false;
            return;

        }

        PlayerStatusSnapshot status = bound.Player.Snapshot;
        float healthRatio = Ratio(status.HealthCurrent, status.HealthMaximum);
        // 本体は即座に減らし、後ろの帯は待ってから本体へ縮める。
        bound.HealthTrail.Update(healthRatio, deltaSeconds);
        UpdateFill(bound.Health, healthRatio);
        UpdateFill(bound.Trail, bound.HealthTrail.Trail);
        UpdateFill(bound.Stamina, Ratio(status.StaminaCurrent, status.StaminaMaximum));
        // 回避の実消費量と現在属性の最大値を毎Frame読み、満タン幅の同じ割合へ目印を置く。
        float thresholdRatio = status.StaminaMaximum > 0.0f ? Math.Clamp(status.DodgeStaminaCost / status.StaminaMaximum,
            0.0f, 1.0f) : 0.0f;
        SpriteRenderer threshold = bound.StaminaThreshold;
        RectTransform mark = threshold.Layout;
        float width = mark.Parent!.Resolve(UIBoard).Size.X;
        float margin = width > 0 ? Math.Clamp(threshold.Size.X * 0.5f / width, 0, 0.5f) : 0.5f;
        float anchor = Math.Clamp(thresholdRatio, margin, 1 - margin);
        mark.SetAnchors(new Vector2(anchor, 0), new Vector2(anchor, 1));
        mark.Position = Vector2.Zero;
        threshold.Visible = status.StaminaMaximum > 0.0f && status.DodgeStaminaCost > 0.0f;
        // 回避1回分に足りない時は色を暗くし、周期的に明るさを変えて知らせる。
        bool insufficient = status.DodgeStaminaCost > 0.0f && status.StaminaCurrent < status.DodgeStaminaCost;
        Vector4 color = bound.StaminaColor;
        if (insufficient) {

            float wave = 0.5f + 0.5f * MathF.Sin(_time * MathF.PI * 2.0f / staminaBlinkSeconds);
            color = new Vector4(color.X * staminaLowDimming, color.Y * staminaLowDimming, color.Z * staminaLowDimming,
                0.35f + 0.65f * wave);

        }
        bound.Stamina.Color = color;

    }
    /// <summary>
    /// 現在値と最大値の割合を0から1で求める。最大値が0以下なら0。
    /// </summary>
    /// <param name="current">現在値</param>
    /// <param name="maximum">最大値</param>
    /// <returns>割合</returns>
    private static float Ratio(float current, float maximum) => maximum > 0.0f ? Math.Clamp(current / maximum, 0.0f, 1.0f) : 0.0f;
    /// <summary>
    /// 左端と高さを固定したまま割合を幅へ変換し、0のときは描画しない。
    /// </summary>
    /// <param name="fill">割合の表示先</param>
    /// <param name="ratio">割合（0から1）</param>
    private static void UpdateFill(SpriteRenderer fill, float ratio) {

        // 親に対する残量の割合と、空のゲージの表示状態を更新する。
        GaugeLayout.SetRatio(fill, ratio);
        fill.Visible = ratio > 0.0f;

    }

}
