using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 画面下中央のボス名・HPゲージ・形態のひし形。今の形態のHPだけを表示し、遅れて減る帯を付け、バリア中は色を変える。数値は出さない。
/// </summary>
[SceneComponent("BossHealthHud")]
public sealed class BossHealthHud : BossHudPart {

    /// <summary>
    /// ボス名を表示する文字のGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? nameText = null;
    /// <summary>
    /// ゲージの背景のSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? back = null;
    /// <summary>
    /// HPの遅れて減る帯のSpriteRendererのGameObjectを保持する。本体より後ろに置く。
    /// </summary>
    [SerializeField]
    private GameObject? trail = null;
    /// <summary>
    /// HPの量を示すSpriteRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fill = null;
    /// <summary>
    /// 減少してから遅れて帯が縮み始めるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float trailDelaySeconds = 0.5f;
    /// <summary>
    /// 遅れて減る帯が縮む速さ（1秒あたりの割合）を保持する。
    /// </summary>
    [SerializeField]
    private float trailSpeedPerSecond = 0.6f;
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
    /// HPの形態表示を使うかを保持する。単一の練習相手ではfalseにする。
    /// </summary>
    [SerializeField]
    private bool showForms = true;
    /// <summary>
    /// 塗りと輪郭を持つ、非表示の段階表示の見本を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? formTemplate = null;
    /// <summary>
    /// 段階の印を並べる中心間隔を保持する。
    /// </summary>
    [SerializeField]
    private float formSpacing = 22;

    /// <summary>
    /// ボス名の表示先を保持する。
    /// </summary>
    private TextRenderer? nameLabel;
    /// <summary>
    /// ゲージ背景を保持する。
    /// </summary>
    private SpriteRenderer? backSprite;
    /// <summary>
    /// 遅れて減る帯を保持する。
    /// </summary>
    private SpriteRenderer? trailSprite;
    /// <summary>
    /// 現在HPの帯を保持する。
    /// </summary>
    private SpriteRenderer? fillSprite;
    /// <summary>
    /// 遅れて減る帯の計算を保持する。
    /// </summary>
    private TrailingGauge? healthTrail;
    /// <summary>
    /// 敵の段階数から生成した印を所有する。
    /// </summary>
    private BossPhaseIndicators? forms;

    /// <summary>
    /// 所有する段階表示を解放する。
    /// </summary>
    public override void OnDestroy() {

        forms?.Dispose();
        forms = null;

    }
    /// <summary>
    /// 表示部品を解決し、設定の値を検証する。
    /// </summary>
    internal override void OnStart() {

        nameLabel = Require<TextRenderer>(nameText, nameof(nameText));
        backSprite = Require<SpriteRenderer>(back, nameof(back));
        trailSprite = Require<SpriteRenderer>(trail, nameof(trail));
        fillSprite = Require<SpriteRenderer>(fill, nameof(fill));
        SettingsValidation.Require(normalColor.Length == 4, "BossHealthHud.normalColor", "RGBAを指定してください。");
        SettingsValidation.Require(barrierColor.Length == 4, "BossHealthHud.barrierColor", "RGBAを指定してください。");
        SettingsValidation.Number(formSpacing, "BossHealthHud.formSpacing", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(trailDelaySeconds, "BossHealthHud.trailDelaySeconds", 0.0f);
        SettingsValidation.Number(trailSpeedPerSecond, "BossHealthHud.trailSpeedPerSecond", 0.0f, inclusiveMinimum: false);

        healthTrail = new TrailingGauge(trailDelaySeconds, trailSpeedPerSecond);
        if (showForms) {

            forms = new BossPhaseIndicators(formTemplate
                ?? throw new InvalidDataException("BossHealthHud.formTemplateを指定してください。"), formSpacing);
            forms.Prepare(BattleHudSources.For(Scene).Enemy?.HealthStageCount ?? 1);

        }

    }
    /// <summary>
    /// 表示の可否、今の形態のHPの幅と遅れて減る帯、バリアの色、ボス名、形態のひし形を更新する。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        if (healthTrail is null || nameLabel is null || backSprite is null || fillSprite is null || trailSprite is null) {

            return;

        }

        nameLabel.Text = status.Visible ? status.Name : string.Empty;
        backSprite.Visible = status.Visible;
        // 帯は本体より減り方が遅いので、本体の割合を先に進めてから帯を求める。
        float ratio = Math.Clamp(status.HealthRatio, 0.0f, 1.0f);
        healthTrail.Update(ratio, deltaSeconds);
        float[] color = status.Barrier ? barrierColor : normalColor;
        fillSprite.Color = new Vector4(color[0], color[1], color[2], color[3]);
        GaugeLayout.SetRatio(fillSprite, ratio);
        fillSprite.Visible = status.Visible && ratio > 0.0f;
        float trail = Math.Clamp(healthTrail.Trail, 0.0f, 1.0f);
        GaugeLayout.SetRatio(trailSprite, trail);
        trailSprite.Visible = status.Visible && trail > ratio;
        forms?.Refresh(status);

    }

}
