using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 光の刃のゲージ（左上）。覚醒の演出中と戦闘中に溜まり具合を幅で表し、操作を受け付ける時は右に案内を出す。
/// 配置はSceneの部品が正本で、ここは表示・幅・案内の文字だけを更新する。
/// </summary>
[SceneComponent("AwakenGaugeHud")]
public sealed class AwakenGaugeHud : Component {

    /// <summary>
    /// ゲージの持ち主の第2形態を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? god = null;
    /// <summary>
    /// ゲージ全体の親（表示を切り替える）を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? root = null;
    /// <summary>
    /// 溜まり具合を表す塗りを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fill = null;
    /// <summary>
    /// 満タンの時に出す操作の案内の文字を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? prompt = null;
    /// <summary>
    /// 満タンの時に並べる色（RGB）を順に保持する。
    /// </summary>
    [SerializeField]
    private float[] rainbowColors = [];
    /// <summary>
    /// 虹の1色分の幅（UIの基準解像度）を保持する。
    /// </summary>
    [SerializeField]
    private float rainbowWidth = 40.0f;
    /// <summary>
    /// 虹が右へ流れる速さ（UIの基準解像度での毎秒）を保持する。
    /// </summary>
    [SerializeField]
    private float rainbowSpeed = 60.0f;
    /// <summary>
    /// 虹の境目の傾き（下へ1進む間に横へずれる量）を保持する。
    /// </summary>
    [SerializeField]
    private float rainbowSlope = 1.0f;
    /// <summary>
    /// 虹の明るさを保持する。
    /// </summary>
    [SerializeField]
    private float rainbowBrightness = 1.0f;

    /// <summary>
    /// 第2形態を保持する。
    /// </summary>
    private DemonGodBossController? _god;
    /// <summary>
    /// 塗りの描画を保持する。
    /// </summary>
    private SpriteRenderer? _fill;
    /// <summary>
    /// 案内の文字の描画を保持する。
    /// </summary>
    private TextRenderer? _prompt;
    /// <summary>
    /// 虹のシェーダーへ渡す値（模様・形・色）を保持する。
    /// </summary>
    private Vector4[] _rainbow = [];
    /// <summary>
    /// 満タンになってからの秒数を保持する。
    /// </summary>
    private float _rainbowTime;

    /// <summary>
    /// 参照を確かめ、最初は隠す。
    /// </summary>
    public override void Start() {

        _god = (god ?? throw new InvalidDataException("AwakenGaugeHud.godを指定してください。"))
            .RequireComponent<DemonGodBossController>("AwakenGaugeHud.godには第2形態が必要です。");
        _fill = (fill ?? throw new InvalidDataException("AwakenGaugeHud.fillを指定してください。"))
            .RequireComponent<SpriteRenderer>("AwakenGaugeHud.fillにはSpriteRendererが必要です。");
        _prompt = (prompt ?? throw new InvalidDataException("AwakenGaugeHud.promptを指定してください。"))
            .RequireComponent<TextRenderer>("AwakenGaugeHud.promptにはTextRendererが必要です。");
        if (root is null) {

            throw new InvalidDataException("AwakenGaugeHud.rootを指定してください。");

        }
        SettingsValidation.Require(rainbowColors.Length is >= 6 and <= 18 && rainbowColors.Length % 3 == 0 && rainbowColors.All(float.IsFinite),
            "AwakenGaugeHud.rainbowColors", "RGBの色を2色から6色まで並べてください。");
        SettingsValidation.Number(rainbowWidth, "AwakenGaugeHud.rainbowWidth", 0.0f, inclusiveMinimum: false);
        _rainbow = new Vector4[2 + rainbowColors.Length / 3];
        for (int index = 2; index < _rainbow.Length; index++) {

            int at = (index - 2) * 3;
            _rainbow[index] = new Vector4(rainbowColors[at], rainbowColors[at + 1], rainbowColors[at + 2], 1.0f);

        }
        SetShown(false);

    }
    /// <summary>
    /// 覚醒の有無・ゲージの溜まり具合・案内を写す。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_god is not { IsRuntimeReady: true } owner || _fill is null || _prompt is null) {

            return;

        }

        // 同じゲージに、演出中は台本の進み具合、戦闘中は光の刃の溜まり具合を描く。
        bool cinematic = owner.Cinematic;
        float? ratio = cinematic ? owner.FirstBladeGauge : owner.PlayerAwakened ? owner.Blade.Gauge : null;
        if (ratio is not { } fillRatio || !owner.GameObject.ActiveInHierarchy || !owner.IsAlive) {

            SetShown(false);
            return;

        }

        GaugeLayout.SetRatio(_fill, fillRatio);
        ShowRainbow(_fill, fillRatio >= 1.0f, deltaSeconds);
        bool ready = owner.Blade.Ready && (!cinematic || owner.WaitingForFirstBlade);
        _prompt.Visible = ready;
        if (ready) {

            // ゲージ横の小さな案内は1行にまとめ、円のボタンだけ部品ごとに改行する。
            _prompt.Text = AwakenBlade.Label(Input).Replace('\n', ' ');

        }
        SetShown(true);

    }

    /// <summary>
    /// 満タンの間だけ、斜めに並べた虹を右へ流す。
    /// </summary>
    /// <param name="sprite">塗りの描画</param>
    /// <param name="full">満タンか</param>
    /// <param name="deltaSeconds">経過秒数</param>
    private void ShowRainbow(SpriteRenderer sprite, bool full, float deltaSeconds) {

        sprite.ShaderEnabled = full;
        _rainbowTime = full ? _rainbowTime + deltaSeconds : 0.0f;
        if (!full) {

            return;

        }

        // 模様は画面のPixelで描くので、UIと同じ倍率で大きさを合わせる。
        (uint width, uint height) = Core.GetClientSize();
        (float scale, _) = UIBoard.ScaleSize(1.0f, 1.0f, width, height);
        _rainbow[0] = new Vector4(_rainbowTime, rainbowWidth * scale, rainbowSpeed * scale, rainbowBrightness);
        _rainbow[1] = new Vector4(rainbowSlope, _rainbow.Length - 2, 0.0f, 0.0f);
        sprite.SetShaderParameters(_rainbow);

    }
    /// <summary>
    /// ゲージ全体を出すか隠す。
    /// </summary>
    /// <param name="shown">出すならtrue</param>
    private void SetShown(bool shown) {

        if (root is not null && root.Active != shown) {

            root.Active = shown;

        }

    }

}
