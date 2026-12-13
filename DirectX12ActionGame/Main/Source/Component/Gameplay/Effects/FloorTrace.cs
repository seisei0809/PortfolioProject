using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 床の模様の線を、決めた順番に沿って光でなぞる演出。線とその順番を書いた画像（Rが線、Gがなぞる順）を床へ投影し、
/// 進み具合より前の線を光らせ、先端を強く光らせる。GameObjectの位置が模様の中心、radiusが模様の半径。
/// </summary>
[SceneComponent("FloorTrace")]
public sealed class FloorTrace : Component {

    /// <summary>
    /// 投影する材質のPathを保持する。
    /// </summary>
    [SerializeField]
    private string material = string.Empty;
    /// <summary>
    /// 模様の半径（m）を保持する。
    /// </summary>
    [SerializeField]
    private float radius = 18.5f;
    /// <summary>
    /// 中心から上下へ投影する範囲（m）を保持する。
    /// </summary>
    [SerializeField]
    private float depth = 2.0f;
    /// <summary>
    /// なぞり終えるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float traceSeconds = 3.3f;
    /// <summary>
    /// なぞり終えた後に光ったまま保つ秒数を保持する。
    /// </summary>
    [SerializeField]
    private float holdSeconds = 2.5f;
    /// <summary>
    /// 消えるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float fadeSeconds = 1.5f;

    /// <summary>
    /// 読み込んだ材質を保持する。
    /// </summary>
    private Material? _material;
    /// <summary>
    /// 床へ投影する面を保持する。準備が済むまでnull。
    /// </summary>
    private Decal? _decal;
    /// <summary>
    /// 再生を始めてからの秒数を保持する。再生していなければ負。
    /// </summary>
    private float _elapsed = -1.0f;

    /// <summary>
    /// 材質を読む。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(material, "FloorTrace.material");
        SettingsValidation.Number(radius, "FloorTrace.radius", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(traceSeconds, "FloorTrace.traceSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        _material = Assets.LoadMaterial(material);

    }
    /// <summary>
    /// 進み具合と消え具合を材質へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (Prepare() is not { } decal || _elapsed < 0.0f || _material is null) {

            return;

        }

        _elapsed += deltaSeconds;
        float progress = Math.Min(_elapsed / traceSeconds, 1.0f) * 1.15f;
        float fade = 1.0f - Math.Clamp((_elapsed - traceSeconds - holdSeconds) / MathF.Max(fadeSeconds, 0.001f), 0.0f, 1.0f);
        _material.SetVector4(MaterialParameterNames.CustomVector0, new Vector4(progress, fade, 0.0f, 0.0f));
        Vector3 center = GameObject.Transform.GetPosition();
        decal.Transform.Position = [center.X, center.Y, center.Z];
        decal.Transform.Scale = [radius * 2.0f, depth * 2.0f, radius * 2.0f];
        decal.Visible = fade > 0.0f;
        if (fade <= 0.0f) {

            _elapsed = -1.0f;

        }

    }
    /// <summary>
    /// 投影面を消す。
    /// </summary>
    public override void OnDestroy() {

        _decal?.Dispose();
        _decal = null;

    }

    /// <summary>
    /// 最初からなぞり始める。
    /// </summary>
    internal void Play() => _elapsed = 0.0f;
    /// <summary>
    /// 光を消して止める。
    /// </summary>
    internal void Stop() {

        _elapsed = -1.0f;
        if (_decal is not null) {

            _decal.Visible = false;

        }

    }

    /// <summary>
    /// 画像の読み込みが済んだら投影面を一度だけ作る。
    /// </summary>
    /// <returns>使える投影面。まだ準備中ならnull</returns>
    private Decal? Prepare() {

        if (_decal is not null || _material is null) {

            return _decal;

        }

        foreach (string texture in _material.Textures.Values) {

            Assets.ThrowIfTextureLoadFailed(texture);
            if (!Assets.IsTextureLoaded(texture)) {

                return null;

            }

        }

        _decal = new Decal(Core, _material) { Visible = false };
        return _decal;

    }

}
