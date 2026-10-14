using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// TextHorizontalAlignmentで使用する列挙値を定義する。
/// </summary>
public enum TextHorizontalAlignment {

    Left,
    Center,
    Right

}

/// <summary>
/// TextRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("TextRenderer")]
public sealed class TextRenderer : Component {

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
    /// UI Positionを保持する。
    /// </summary>
    [SerializeField]
    private float[] position = [0.0f, 0.0f];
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
    /// UI Anchorを保持する。
    /// </summary>
    [SerializeField]
    private UIAnchor anchor = UIAnchor.TopLeft;
    /// <summary>
    /// Horizontal Alignmentを保持する。
    /// </summary>
    [SerializeField]
    private TextHorizontalAlignment alignment = TextHorizontalAlignment.Left;

    /// <summary>
    /// Native Textを保持する。
    /// </summary>
    private NativeText? _nativeText;
    /// <summary>
    /// Last Textを保持する。
    /// </summary>
    private string _lastText = string.Empty;

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeText is not null;

    /// <summary>
    /// HUDに表示する文字列を取得または設定する。
    /// </summary>
    public string Text { get => text; set => text = value ?? throw new ArgumentNullException(nameof(value)); }
    /// <summary>
    /// Anchorからの表示位置（UIの基準解像度での座標）を取得または設定する。
    /// </summary>
    public Vector2 Position {

        get => new(position[0], position[1]);
        set {

            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y)) {

                throw new ArgumentOutOfRangeException(nameof(value));

            }

            position[0] = value.X;
            position[1] = value.Y;

        }

    }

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
    /// Native Dataを生成する。
    /// </summary>
    private CoreTextData CreateNativeData() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        (uint clientWidth, uint clientHeight) = Core.GetClientSize();
        (float x, float y) = UIBoard.ScalePosition(position[0], position[1], clientWidth, clientHeight, anchor);
        (_, float scaledFontSize) = UIBoard.ScaleSize(fontSize, fontSize, clientWidth, clientHeight);
        CoreTextData data = new() {

            fontSize = scaledFontSize,
            layer = layer,
            alignment = alignment switch {

                TextHorizontalAlignment.Left => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Left,
                TextHorizontalAlignment.Center => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Center,
                TextHorizontalAlignment.Right => CoreTextHorizontalAlignment.CoreTextHorizontalAlignment_Right,
                _ => throw new ArgumentOutOfRangeException("Alignment")},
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

        if (string.IsNullOrWhiteSpace(font) || position.Length != 2 || color.Length != 4 || position.Any(value => !float.IsFinite(value)) || color.Any(value => !float.IsFinite(value)) || !float.IsFinite(fontSize) || fontSize <= 0.0f || !float.IsFinite(layer) || !Enum.IsDefined(alignment)) {

            throw new InvalidDataException("TextRenderer settings are invalid.");

        }

    }

}
