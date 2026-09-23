using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// SpriteRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("SpriteRenderer")]
public sealed class SpriteRenderer : Component
{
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
    /// native Spriteを保持する。
    /// </summary>
    private NativeSprite? _nativeSprite;

    /// <summary>
    /// Readyかどうかを取得する。
    /// </summary>
    internal bool IsReady => _nativeSprite is not null;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        Validate();
        if (!string.IsNullOrWhiteSpace(texture))
        {
            Assets.LoadTextureAsync(texture);
        }
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds)
    {
        if (_nativeSprite is not null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(texture))
        {
            _nativeSprite = Core.CreateSprite(string.Empty, CreateNativeData());
            return;
        }

        Assets.ThrowIfTextureLoadFailed(texture);
        if (Assets.IsTextureLoaded(texture))
        {
            // Texture Decode完了後、GPU Resource作成だけをMain Threadで行う。
            _nativeSprite = Core.CreateSprite(texture, CreateNativeData());
        }
    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render()
    {
        _nativeSprite?.SetData(CreateNativeData());
    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeSprite?.Dispose();
        _nativeSprite = null;
    }
    /// <summary>
    /// GameObject.ActiveまたはEnabled変更時にNative SpriteのVisibleを即時同期する。
    /// Visible Property自体は利用者が指定した描画可否として保持する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active)
    {
        _nativeSprite?.SetData(CreateNativeData());
    }

    /// <summary>
    /// Native Dataを生成する。
    /// </summary>
    private CoreSpriteData CreateNativeData()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        (uint clientWidth, uint clientHeight) = Core.GetClientSize();
        (float x, float y) = UIBoard.ScalePosition(
            position[0], position[1], clientWidth, clientHeight, anchor);
        (float width, float height) = UIBoard.ScaleSize(
            size[0], size[1], clientWidth, clientHeight);
        /// <summary>
        /// dataを保持する。
        /// </summary>
        CoreSpriteData data = new()
        {
            layer = layer,
            visible = visible && IsEffectivelyActive ? 1 : 0
        };
        data.position[0] = x;
        data.position[1] = y;
        data.size[0] = width;
        data.size[1] = height;
        data.color[0] = color[0];
        data.color[1] = color[1];
        data.color[2] = color[2];
        data.color[3] = color[3];
        return data;
    }
    /// <summary>
    /// 対象の設定値を検証する。
    /// </summary>
    private void Validate()
    {
        if (position.Length != 2 || size.Length != 2 || color.Length != 4 ||
            size.Any(value => !float.IsFinite(value) || value <= 0.0f) ||
            position.Any(value => !float.IsFinite(value)) ||
            color.Any(value => !float.IsFinite(value)))
        {
            throw new InvalidDataException("SpriteRenderer settings are invalid.");
        }
    }
}
