using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出を飛ばせる間だけ右上へ操作の案内を出し、左右のトリガーの同時押し（キーボードはキー）でスキップを始める。
/// スキップ中は画面を黒で覆い、早送りが終わったら黒を外す。配置はSceneの部品が正本。
/// </summary>
[SceneComponent("CinematicSkipView")]
public sealed class CinematicSkipView : Component {

    /// <summary>
    /// 操作の案内の文字を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? prompt = null;
    /// <summary>
    /// スキップ中に画面を覆う黒を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fade = null;

    /// <summary>
    /// トリガーを押したとみなす深さを保持する。
    /// </summary>
    private const float TriggerPress = 0.5f;
    /// <summary>
    /// 黒を濃く・薄くする速さ（1秒あたりの不透明度）を保持する。
    /// </summary>
    private const float FadeSpeed = 6.0f;
    /// <summary>
    /// 案内の文字の描画を保持する。
    /// </summary>
    private TextRenderer? _prompt;
    /// <summary>
    /// 黒の描画を保持する。
    /// </summary>
    private SpriteRenderer? _fade;
    /// <summary>
    /// 操作を読むAction Mapを保持する。
    /// </summary>
    private InputActionMap? _map;
    /// <summary>
    /// 前のFrameで両方のトリガーを押していたかを保持する。押し続けで何度も始めない。
    /// </summary>
    private bool _held;
    /// <summary>
    /// 黒の現在の不透明度を保持する。
    /// </summary>
    private float _fadeAlpha;

    /// <summary>
    /// 参照を確かめ、案内と黒を隠す。
    /// </summary>
    public override void Start() {

        _prompt = (prompt ?? throw new InvalidDataException("CinematicSkipView.promptを指定してください。"))
            .RequireComponent<TextRenderer>("CinematicSkipView.promptにはTextRendererが必要です。");
        _fade = (fade ?? throw new InvalidDataException("CinematicSkipView.fadeを指定してください。"))
            .RequireComponent<SpriteRenderer>("CinematicSkipView.fadeにはSpriteRendererが必要です。");
        _map = Input.GetActionMap("UI");
        _prompt.Visible = false;
        _fade.Visible = false;

    }
    /// <summary>
    /// 飛ばせる間は案内を出して入力を読み、スキップ中は黒で覆う。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数（スキップ中は早送りの倍率が掛かる）</param>
    public override void Update(float deltaSeconds) {

        if (_prompt is null || _fade is null || _map is null) {

            return;

        }

        CinematicSkip skip = Context.CinematicSkip;
        bool chord = _map.GetAction("SkipCinematicLeft").ReadFloat() >= TriggerPress && _map.GetAction("SkipCinematicRight").ReadFloat() >= TriggerPress;
        bool pressed = (chord && !_held) || _map.GetAction("SkipCinematic").WasPressedThisFrame();
        _held = chord;
        // メニューを開いて戦闘を止めている間は受け付けない。
        bool available = skip.Available && !skip.Skipping && !Context.SimulationPaused;
        if (available && pressed) {

            skip.Request();
            available = false;

        }

        _prompt.Visible = available;
        if (available) {

            _prompt.Text = Label() + "  スキップ";

        }

        // 早送りの倍率を戻した実時間で、黒を濃く・薄くする。
        float realDelta = deltaSeconds / skip.TimeScale;
        float target = skip.Skipping ? 1.0f : 0.0f;
        _fadeAlpha = MathF.Abs(target - _fadeAlpha) <= FadeSpeed * realDelta ? target : _fadeAlpha + MathF.Sign(target - _fadeAlpha) * FadeSpeed * realDelta;
        _fade.Visible = _fadeAlpha > 0.0f;
        _fade.Color = _fade.Color with { W = _fadeAlpha };

    }

    /// <summary>
    /// 接続中のゲームパッドがあれば左右のトリガー、無ければキーボードのキーの表記を返す。
    /// </summary>
    /// <returns>操作の表記</returns>
    private string Label() {

        GamepadDeviceInfo? pad = Input.SelectedGamepad is { Connected: true } selected ? selected : Input.ConnectedGamepads.FirstOrDefault();
        return pad is null
            ? InputLabels.For(Input, null, "SkipCinematic")
            : InputLabels.For(Input, pad.Layout, "SkipCinematicLeft") + " + " + InputLabels.For(Input, pad.Layout, "SkipCinematicRight");

    }

}
