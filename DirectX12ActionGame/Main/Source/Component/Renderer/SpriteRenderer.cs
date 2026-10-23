using Seisei3DActionGame.Gameplay;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// SpriteRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("SpriteRenderer")]
public sealed class SpriteRenderer : Component {

    /// <summary>
    /// Texture Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string texture = string.Empty;
    /// <summary>
    /// UI Positionを保持する。
    /// </summary>
    [SerializeField]
    private float[] position = [0.0f, 0.0f];
    /// <summary>
    /// UI Sizeを保持する。
    /// </summary>
    [SerializeField]
    private float[] size = [100.0f, 100.0f];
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
    /// UI Anchorを保持する。
    /// </summary>
    [SerializeField]
    private UIAnchor anchor = UIAnchor.TopLeft;
    /// <summary>
    /// 扇形の切り取りを有効にするかを保持する。無効なら全体を表示する。
    /// </summary>
    private bool radialFillEnabled = false;
    /// <summary>
    /// 扇形の切り取りで表示する割合（0から1）を保持する。
    /// </summary>
    private float radialFill = 1.0f;

    /// <summary>
    /// native Spriteを保持する。
    /// </summary>
    private NativeSprite? _nativeSprite;

    /// <summary>
    /// Anchorからの表示位置（UIの基準解像度での座標、スプライトの左上）を取得または設定する。
    /// </summary>
    public Vector2 Position { get => new(position[0], position[1]); set { position[0] = value.X; position[1] = value.Y; } }
    /// <summary>
    /// 表示サイズ（UIの基準解像度での幅と高さ）を取得または設定する。0以下は最小値へ丸める。
    /// </summary>
    public Vector2 Size { get => new(size[0], size[1]); set { size[0] = MathF.Max(value.X, 0.01f); size[1] = MathF.Max(value.Y, 0.01f); } }
    /// <summary>
    /// 色（RGBA）を取得または設定する。
    /// </summary>
    public Vector4 Color { get => new(color[0], color[1], color[2], color[3]); set { color[0] = value.X; color[1] = value.Y; color[2] = value.Z; color[3] = value.W; } }
    /// <summary>
    /// 描画するかを取得または設定する。
    /// </summary>
    public bool Visible { get => visible; set => visible = value; }
    /// <summary>
    /// 扇形の切り取りを有効にするかを取得または設定する。無効な時は全体を表示する。
    /// </summary>
    public bool RadialFillEnabled { get => radialFillEnabled; set => radialFillEnabled = value; }
    /// <summary>
    /// 扇形の切り取りで表示する割合（0から1）を取得または設定する。12時を0として時計回りに測る。有限な0から1以外は拒否する。
    /// </summary>
    public float RadialFill { get => radialFill; set { if (!float.IsFinite(value) || value < 0.0f || value > 1.0f) { throw new ArgumentOutOfRangeException(nameof(value), "RadialFill must be a finite value from 0 to 1."); } radialFill = value; } }
    /// <summary>
    /// 表示内容の更新・読込を続けたまま、演出中の描画参加を切り替える。
    /// </summary>
    public bool PresentationVisible { get; set; } = true;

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
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeSprite is not null) {

            return;

        }

        if (string.IsNullOrWhiteSpace(texture)) {

            _nativeSprite = Core.CreateSprite(string.Empty, CreateNativeData());
            return;

        }

        Assets.ThrowIfTextureLoadFailed(texture);
        if (Assets.IsTextureLoaded(texture)) {

            // Texture Decode完了後、GPU Resource作成だけをMain Threadで行う。
            _nativeSprite = Core.CreateSprite(texture, CreateNativeData());

        }

    }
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
    /// コードから追加するSpriteの、Textureと配置の基準と描画順を設定する。Component追加時のcallbackから、Startより前に呼ぶ。
    /// </summary>
    /// <param name="textureAsset">Texture Asset Path。空なら単色の矩形</param>
    /// <param name="uiAnchor">UIの配置基準</param>
    /// <param name="drawLayer">描画順。大きいほど手前</param>
    internal void Configure(string textureAsset, UIAnchor uiAnchor, float drawLayer) {

        texture = textureAsset;
        anchor = uiAnchor;
        layer = drawLayer;

    }

    /// <summary>
    /// Native Dataを生成する。
    /// </summary>
    private CoreSpriteData CreateNativeData() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        (uint clientWidth, uint clientHeight) = Core.GetClientSize();
        (float x, float y) = UIBoard.ScalePosition(position[0], position[1], clientWidth, clientHeight, anchor);
        (float width, float height) = UIBoard.ScaleSize(size[0], size[1], clientWidth, clientHeight);
        CoreSpriteData data = new() {

            layer = layer,
            visible = visible && PresentationVisible && IsEffectivelyActive ? 1 : 0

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
        return data;

    }
    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate() {

        SettingsValidation.Require(position.Length == 2, "SpriteRenderer.position", "two values required");
        SettingsValidation.Require(size.Length == 2, "SpriteRenderer.size", "two values required");
        SettingsValidation.Require(color.Length == 4, "SpriteRenderer.color", "four values required");
        SettingsValidation.Require(size.All(value => float.IsFinite(value) && value > 0.0f), "SpriteRenderer.size", "positive finite values required");
        SettingsValidation.Require(position.All(value => float.IsFinite(value)), "SpriteRenderer.position", "finite values required");
        SettingsValidation.Require(color.All(value => float.IsFinite(value)), "SpriteRenderer.color", "finite values required");

    }

}
