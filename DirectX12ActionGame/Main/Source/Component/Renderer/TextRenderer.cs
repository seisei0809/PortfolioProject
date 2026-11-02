using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// TextRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("TextRenderer")]
public sealed class TextRenderer : Component, IScenePreparation {

    /// <summary>
    /// Font Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string font = "Fonts/Default.font.json";
    /// <summary>
    /// 描画するTextを保持する。
    /// </summary>
    [SerializeField]
    private string text = string.Empty;
    /// <summary>
    /// Text Colorを保持する。
    /// </summary>
    [SerializeField]
    private float[] color = [1.0f, 1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Font Sizeを保持する。
    /// </summary>
    [SerializeField]
    private float fontSize = 32.0f;
    /// <summary>
    /// Drawing Layerを保持する。
    /// </summary>
    [SerializeField]
    private float layer = 0.0f;
    /// <summary>
    /// Textを描画するかを保持する。
    /// </summary>
    [SerializeField]
    private bool visible = true;
    /// <summary>
    /// Horizontal Alignmentを保持する。
    /// </summary>
    [SerializeField]
    private TextHorizontalAlignment alignment = TextHorizontalAlignment.Left;

    /// <summary>
    /// 同じObjectのUI配置部品を保持する。配置の正本はこの部品に限定する。
    /// </summary>
    private RectTransform? rect;

    /// <summary>
    /// Native Textを保持する。
    /// </summary>
    private NativeText? _nativeText;
    /// <summary>
    /// Last Textを保持する。
    /// </summary>
    private string _lastText = string.Empty;

    /// <summary>
    /// 親子の矩形配置を取得する。空間配置と描画状態を分けて更新する。
    /// </summary>
    public RectTransform Layout => rect ??= GameObject.RequireComponent<RectTransform>("UIの描画部品と同じGameObjectへRectTransformを付けてください。");
    /// <summary>
    /// Sceneの表示開始に必要な準備が完了したかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => IsReady;

    /// <summary>
    /// HUDに表示する文字列を取得または設定する。
    /// </summary>
    public string Text { get => text; set => text = value ?? throw new ArgumentNullException(nameof(value), "参照にはnullを指定できません。"); }
    /// <summary>
    /// 文字の水平方向の揃えを取得または設定する。
    /// </summary>
    public TextHorizontalAlignment Alignment { get => alignment; set => alignment = value; }
    /// <summary>
    /// 文字色（RGBA）を取得または設定する。
    /// </summary>
    public Vector4 Color { get => new(color[0], color[1], color[2],
        color[3]); set { color[0] = value.X; color[1] = value.Y; color[2] = value.Z; color[3] = value.W; } }
    /// <summary>
    /// 文字の大きさ（UIの基準解像度でのPixel）を取得または設定する。
    /// </summary>
    public float FontSize { get => fontSize; set => fontSize = MathF.Max(value, 1.0f); }
    /// <summary>
    /// 描画するかを取得または設定する。
    /// </summary>
    public bool Visible { get => visible; set => visible = value; }
    /// <summary>
    /// 親のアンカーから自身のピボットまでの距離を取得または設定する。
    /// </summary>
    public Vector2 Position { get => Layout.Position; set => Layout.Position = value; }

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeText is not null;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        Validate();
        Assets.LoadFontAsync(font);

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeText is not null) {

            return;

        }

        Assets.ThrowIfFontLoadFailed(font);
        if (!Assets.IsFontLoaded(font)) {

            return;

        }

        FontResource fontResource = Assets.GetFontResource(font);
        NativeFont nativeFont = fontResource.Bind(Core);
        _nativeText = Core.CreateText(nativeFont, text, CreateNativeData());
        _lastText = text;

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render() {

        if (_nativeText is null) {

            return;

        }

        if (!string.Equals(_lastText, text, StringComparison.Ordinal)) {

            _nativeText.SetText(text);
            _lastText = text;

        }

        _nativeText.SetData(CreateNativeData());

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeText?.Dispose();
        _nativeText = null;
        _lastText = string.Empty;

    }

    /// <summary>
    /// GameObject.ActiveまたはEnabled変更時にTextの描画可否をNativeへ即時同期する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        _nativeText?.SetData(CreateNativeData());

    }

    /// <summary>
    /// 未開始の複製へ字体と描画設定をコピーし、Native Textは個別に準備する。
    /// </summary>
    /// <param name="source">非表示の見本</param>
    internal void CopyConfigurationFrom(TextRenderer source) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("テキストの設定はStartより前にコピーしてください。");

        }
        font = source.font;
        text = source.text;
        color = (float[])source.color.Clone();
        fontSize = source.fontSize;
        layer = source.layer;
        visible = source.visible;
        alignment = source.alignment;
        Enabled = source.Enabled;

    }
    /// <summary>
    /// Native Dataを生成する。
    /// </summary>
    private CoreTextData CreateNativeData() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        (uint clientWidth, uint clientHeight) = Core.GetClientSize();
        UIRect bounds = Layout.Resolve(UIBoard);
        float horizontal = alignment == TextHorizontalAlignment.Center ? 0.5f : alignment == TextHorizontalAlignment.Right ? 1.0f : 0.0f;
        (float x, float y) = UIBoard.ScalePosition(bounds.Position.X + bounds.Size.X * horizontal, bounds.Position.Y, clientWidth, clientHeight);
        (_, float scaledFontSize) = UIBoard.ScaleSize(fontSize, fontSize, clientWidth, clientHeight);
        CoreTextData data = new() {

            fontSize = scaledFontSize,
            layer = layer,
            alignment = alignment switch {

                TextHorizontalAlignment.Left => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Left,
                TextHorizontalAlignment.Center => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Center,
                TextHorizontalAlignment.Right => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Right,
                _ => throw new ArgumentOutOfRangeException("Alignment", "指定された値が許容範囲外です。")},
            visible = visible && IsEffectivelyActive ? 1 : 0

        };
        data.position[0] = x;
        data.position[1] = y;
        data.color[0] = color[0];
        data.color[1] = color[1];
        data.color[2] = color[2];
        data.color[3] = color[3];
        return data;

    }
    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate() {

        SettingsValidation.Text(font, "TextRenderer.font");
        SettingsValidation.Require(color.Length == 4, "TextRenderer.color", "四つの値を指定してください。");
        SettingsValidation.Require(color.All(value => float.IsFinite(value)), "TextRenderer.color", "各要素に有限値を指定してください。");
        SettingsValidation.Number(fontSize, "TextRenderer.fontSize", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(layer, "TextRenderer.layer");
        SettingsValidation.Require(Enum.IsDefined(alignment), "TextRenderer.alignment", "定義済みの配置方法を指定してください。");

    }

}
