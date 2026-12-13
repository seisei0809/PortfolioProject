using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// SpriteRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("SpriteRenderer")]
public sealed class SpriteRenderer : Component, IScenePreparation {

    /// <summary>
    /// Texture Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string texture = string.Empty;
    /// <summary>
    /// Sprite Colorを保持する。
    /// </summary>
    [SerializeField]
    private float[] color = [1.0f, 1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Drawing Layerを保持する。
    /// </summary>
    [SerializeField]
    private float layer = 0.0f;
    /// <summary>
    /// Spriteを描画するかを保持する。
    /// </summary>
    [SerializeField]
    private bool visible = true;
    /// <summary>
    /// 元画像の端を保つ9分割描画を有効にするかを保持する。
    /// </summary>
    [SerializeField]
    private bool sliced;
    /// <summary>
    /// 左・上・右・下の固定領域を元画像のPixelで保持する。
    /// </summary>
    [SerializeField]
    private float[] sliceBorders = [0, 0, 0, 0];
    /// <summary>
    /// UI基準座標1単位に対応する元画像のPixel数を保持する。
    /// </summary>
    [SerializeField]
    private float pixelsPerUnit = 1.0f;
    /// <summary>
    /// ShaderEnabledの間に使うピクセルシェーダーのAsset Pathを保持する。空文字なら差し替えない。
    /// </summary>
    [SerializeField]
    private string shader = string.Empty;

    /// <summary>
    /// 扇形の切り取りを有効にするかを保持する。無効なら全体を表示する。
    /// </summary>
    private bool radialFillEnabled = false;
    /// <summary>
    /// 扇形の切り取りで表示する割合（0から1）を保持する。
    /// </summary>
    private float radialFill = 1.0f;

    /// <summary>
    /// 同じObjectのUI配置部品を保持する。配置の正本はこの部品に限定する。
    /// </summary>
    private RectTransform? rect;

    /// <summary>
    /// 専用のシェーダーで描くかを保持する。
    /// </summary>
    private bool _shaderEnabled;
    /// <summary>
    /// native Spriteを保持する。
    /// </summary>
    private NativeSprite? _nativeSprite;

    /// <summary>
    /// 親子の矩形配置を取得する。空間配置と描画状態を分けて更新する。
    /// </summary>
    public RectTransform Layout => rect ??= GameObject.RequireComponent<RectTransform>("UIの描画部品と同じGameObjectへRectTransformを付けてください。");
    /// <summary>
    /// Sceneの表示開始に必要な準備が完了したかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => IsReady;

    /// <summary>
    /// 親のアンカーから自身のピボットまでの距離を取得または設定する。
    /// </summary>
    public Vector2 Position { get => Layout.Position; set => Layout.Position = value; }
    /// <summary>
    /// 表示サイズ（UIの基準解像度での幅と高さ）を取得または設定する。0以下は最小値へ丸める。
    /// </summary>
    public Vector2 Size {

        get => Layout.Resolve(GameObject.Scene!.LayoutBoard).Size;
        set {

            Vector2 clamped = Vector2.Max(new Vector2(0.01f), value);
            if (!float.IsFinite(clamped.X) || !float.IsFinite(clamped.Y)) {

                throw new ArgumentOutOfRangeException(nameof(value), "指定された値が許容範囲外です。");

            }
            Layout.SetSize(clamped, GameObject.Scene!.LayoutBoard);

        }

    }
    /// <summary>
    /// 色（RGBA）を取得または設定する。
    /// </summary>
    public Vector4 Color { get => new(color[0], color[1], color[2],
        color[3]); set { color[0] = value.X; color[1] = value.Y; color[2] = value.Z; color[3] = value.W; } }
    /// <summary>
    /// 描画するかを取得または設定する。
    /// </summary>
    public bool Visible { get => visible; set => visible = value; }
    /// <summary>
    /// 扇形の切り取りを有効にするかを取得または設定する。無効な時は全体を表示する。
    /// </summary>
    public bool RadialFillEnabled { get => radialFillEnabled; set { if (value && sliced) { throw new InvalidOperationException("円形の塗りとスライス描画は併用できません。"); } radialFillEnabled = value; } }
    /// <summary>
    /// 9分割描画を有効にするかを取得または設定する。扇形の切り取りとは併用しない。
    /// </summary>
    public bool Sliced { get => sliced; set { if (value && radialFillEnabled) { throw new InvalidOperationException("円形の塗りとスライス描画は併用できません。"); } sliced = value; } }
    /// <summary>
    /// 左・上・右・下の固定領域を元画像のPixelで取得または設定する。画像の内側に中央を残すこと。
    /// </summary>
    public Vector4 SliceBorders { get => new(sliceBorders[0], sliceBorders[1], sliceBorders[2],
        sliceBorders[3]); set { if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z) || !float.IsFinite(value.W) || value.X < 0 || value.Y < 0 || value.Z < 0 || value.W < 0) { throw new ArgumentOutOfRangeException(nameof(value),
        "スライスの境界幅には0以上の有限値を指定してください。"); } sliceBorders = [value.X, value.Y, value.Z, value.W]; } }
    /// <summary>
    /// UI基準座標1単位あたりの元画像のPixel数を取得または設定する。固定領域も画面解像度に合わせて拡大する。
    /// </summary>
    public float PixelsPerUnit { get => pixelsPerUnit; set { if (!float.IsFinite(value) || value <= 0) { throw new ArgumentOutOfRangeException(nameof(value),
        "PixelsPerUnitには正の有限値を指定してください。"); } pixelsPerUnit = value; } }
    /// <summary>
    /// 扇形の切り取りで表示する割合（0から1）を取得または設定する。12時を0として時計回りに測る。有限な0から1以外は拒否する。
    /// </summary>
    public float RadialFill { get => radialFill; set { if (!float.IsFinite(value) || value < 0.0f || value > 1.0f) { throw new ArgumentOutOfRangeException(nameof(value),
        "RadialFillには0から1の有限値を指定してください。"); } radialFill = value; } }

    /// <summary>
    /// 設定した専用のシェーダーで描くかを取得または設定する。falseなら標準で描く。
    /// </summary>
    public bool ShaderEnabled {

        get => _shaderEnabled;
        set {

            if (value && shader.Length == 0) {

                throw new InvalidOperationException("SpriteRenderer.shaderを設定してください。");

            }
            if (_shaderEnabled == value) {

                return;

            }
            _shaderEnabled = value;
            _nativeSprite?.SetShader(value ? shader : string.Empty);

        }

    }
    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeSprite is not null;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        Validate();
        if (!string.IsNullOrWhiteSpace(texture)) {

            Assets.LoadTextureAsync(texture);

        }

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeSprite is not null) {

            return;

        }

        if (string.IsNullOrWhiteSpace(texture)) {

            _nativeSprite = Core.CreateSprite(string.Empty, CreateNativeData());
            PrepareShader();
            return;

        }

        Assets.ThrowIfTextureLoadFailed(texture);
        if (Assets.IsTextureLoaded(texture)) {

            // Texture Decode完了後、GPU Resource作成だけをMain Threadで行う。
            _nativeSprite = Core.CreateSprite(texture, CreateNativeData());
            PrepareShader();

        }

    }
    /// <summary>
    /// 専用のシェーダーへ渡す値を設定する。準備が終わる前は何もしない。
    /// </summary>
    /// <param name="values">並べた値。1個から8個まで</param>
    public void SetShaderParameters(ReadOnlySpan<Vector4> values) => _nativeSprite?.SetShaderParameters(values);
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render() {

        _nativeSprite?.SetData(CreateNativeData());

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeSprite?.Dispose();
        _nativeSprite = null;

    }

    /// <summary>
    /// GameObject.ActiveまたはEnabled変更時にNative SpriteのVisibleを即時同期する。
    /// Visible Property自体は利用者が指定した描画可否として保持する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        _nativeSprite?.SetData(CreateNativeData());

    }

    /// <summary>
    /// 未開始の複製へ素材と描画設定をコピーし、Native Resourceは個別に準備する。
    /// </summary>
    /// <param name="source">非表示の見本</param>
    internal void CopyConfigurationFrom(SpriteRenderer source) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("Spriteの設定はStartより前にコピーしてください。");

        }
        texture = source.texture;
        color = (float[])source.color.Clone();
        layer = source.layer;
        visible = source.visible;
        sliced = source.sliced;
        sliceBorders = (float[])source.sliceBorders.Clone();
        pixelsPerUnit = source.pixelsPerUnit;
        shader = source.shader;
        radialFillEnabled = source.radialFillEnabled;
        radialFill = source.radialFill;
        Enabled = source.Enabled;

    }
    /// <summary>
    /// 生成した表示を開始する前に、定義が指定する素材へ差し替える。
    /// </summary>
    /// <param name="path">TextureのAsset Path</param>
    internal void ConfigureTexture(string path) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("テクスチャはStartより前に設定してください。");

        }
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        texture = path;

    }
    /// <summary>
    /// 専用のシェーダーを表示の前に用意し、初めて使う時に止まらないようにする。
    /// </summary>
    private void PrepareShader() {

        if (shader.Length == 0 || _nativeSprite is null) {

            return;

        }
        _nativeSprite.SetShader(shader);
        if (!_shaderEnabled) {

            _nativeSprite.SetShader(string.Empty);

        }

    }
    /// <summary>
    /// Native Dataを生成する。
    /// </summary>
    private CoreSpriteData CreateNativeData() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        (uint clientWidth, uint clientHeight) = Core.GetClientSize();
        UIRect bounds = Layout.Resolve(UIBoard);
        (float x, float y) = UIBoard.ScalePosition(bounds.Position.X, bounds.Position.Y, clientWidth, clientHeight);
        Vector2 resolvedSize = bounds.Size;
        (float width, float height) = UIBoard.ScaleSize(MathF.Max(1, resolvedSize.X), MathF.Max(1, resolvedSize.Y), clientWidth, clientHeight);
        CoreSpriteData data = new() {

            layer = layer,
            visible = visible && IsEffectivelyActive && resolvedSize.X > 0 && resolvedSize.Y > 0 ? 1 : 0

        };
        data.position[0] = x;
        data.position[1] = y;
        data.size[0] = width;
        data.size[1] = height;
        data.color[0] = color[0];
        data.color[1] = color[1];
        data.color[2] = color[2];
        data.color[3] = color[3];
        data.radialFillEnabled = radialFillEnabled ? 1 : 0;
        data.radialFill = radialFill;
        // 端の大きさは残量では変えず、基準解像度と素材のPixel密度だけで決める。
        (float scaleX, float scaleY) = UIBoard.ScaleSize(1, 1, clientWidth, clientHeight);
        data.sliced = sliced ? 1 : 0;
        for (int index = 0; index < 4; ++index) {

            data.sliceBorders[index] = sliceBorders[index];

        }
        data.sliceScale[0] = scaleX / pixelsPerUnit;
        data.sliceScale[1] = scaleY / pixelsPerUnit;
        return data;

    }
    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate() {

        SettingsValidation.Require(sliceBorders.Length == 4 && sliceBorders.All(value => float.IsFinite(value) && value >= 0),
            "SpriteRenderer.sliceBorders", "四辺のピクセル幅には0以上の有限値を指定してください。");
        SettingsValidation.Require(float.IsFinite(pixelsPerUnit) && pixelsPerUnit > 0, "SpriteRenderer.pixelsPerUnit",
            "正の有限値を指定してください。");
        SettingsValidation.Require(!sliced || !radialFillEnabled, "SpriteRenderer.sliced", "円形の塗りとは併用できません。");
        SettingsValidation.Require(color.Length == 4, "SpriteRenderer.color", "四つの値を指定してください。");
        SettingsValidation.Require(color.All(value => float.IsFinite(value)), "SpriteRenderer.color", "各要素に有限値を指定してください。");

    }

}
