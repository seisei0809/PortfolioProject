using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターの輪郭を光らせる。元のモデルに重ねて描くパスを1個借り、縁だけを描く指定（ModelPass.ScreenMarginPixels）と模様の材質を渡す。
/// 描画側が体を1回だけ専用の深度へ描き、体から数Pixel以内の画素だけを塗るので、面の向きに左右されず、縁が途切れない。
/// 呼び出し側が渡す4色を等間隔に並べ、色の間を補間しながら流す。
/// </summary>
[SceneComponent("CharacterOutline")]
public sealed class CharacterOutline : Component, IScenePreparation {

    /// <summary>
    /// 輪郭の材質のPathを保持する。
    /// </summary>
    [SerializeField]
    private string material = string.Empty;
    /// <summary>
    /// 輪郭の太さ（Pixel）を保持する。
    /// </summary>
    [SerializeField]
    private float widthPixels = 3.0f;
    /// <summary>
    /// 模様の間隔（Pixel）を保持する。
    /// </summary>
    [SerializeField]
    private float patternSpacing = 90.0f;
    /// <summary>
    /// 模様の流れる速さ（Pixel/秒）を保持する。
    /// </summary>
    [SerializeField]
    private float patternSpeed = 160.0f;
    /// <summary>
    /// 明るさを保持する。1より大きいとBloomで光る。
    /// </summary>
    [SerializeField]
    private float brightness = 3.0f;
    /// <summary>
    /// 出した時に輪郭の幅を0から広げ切るまでの秒数を保持する（0なら一度に出す）。纏い始める様子を見せる。
    /// </summary>
    [SerializeField]
    private float appearSeconds = 0.0f;

    /// <summary>
    /// 読み込んだ材質を保持する。
    /// </summary>
    private Material? _material;
    /// <summary>
    /// 輪郭を描く元の骨付きモデルを保持する。
    /// </summary>
    private RiggedModelRenderer? _source;
    /// <summary>
    /// 縁だけを重ねて描くパスを保持する。準備するまではnull。
    /// </summary>
    private ModelPass? _pass;
    /// <summary>
    /// 輪郭のパスを描く順番。全ての不透明面の後に描く。
    /// </summary>
    private const int OutlineDrawOrder = 1;
    /// <summary>
    /// 輪郭を出しているかを保持する。
    /// </summary>
    private bool _shown;
    /// <summary>
    /// 出してからの秒数を保持する。
    /// </summary>
    private float _time;

    /// <summary>
    /// 輪郭を出しているかを取得する。
    /// </summary>
    internal bool Shown => _shown;
    /// <summary>
    /// 輪郭を画面効果の後に描くかを取得または設定する。周りを暗くする演出（CharacterSpotlight）の間だけtrueにして、輪郭を暗くしない。
    /// </summary>
    internal bool OverScreenEffects { get; set; }

    /// <summary>
    /// ロード中にパスと材質の準備が終わったかを取得する。ゲーム中は表示の有効・無効を切り替えるだけにする。
    /// </summary>
    bool IScenePreparation.IsPrepared => _pass is not null;

    /// <summary>
    /// 材質と元のモデルを確かめる。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(material, "CharacterOutline.material");
        SettingsValidation.Number(widthPixels, "CharacterOutline.widthPixels", 0.0f, 8.0f, inclusiveMinimum: false);
        SettingsValidation.Number(appearSeconds, "CharacterOutline.appearSeconds", 0.0f);
        _material = Assets.LoadMaterial(material);
        _source = GameObject.RequireComponent<RiggedModelRenderer>("CharacterOutlineには同じGameObjectの骨付きモデルが必要です。");

    }
    /// <summary>
    /// 模様の時間を進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        // 元のモデルの準備ができたら、表示する前（ロード中）にパスと材質を用意しておく。
        if (_pass is null && _source is { IsReady: true } source) {

            Prepare(source);

        }

        if (!_shown || _material is null) {

            return;

        }

        _time += deltaSeconds;
        _material.SetVector4(MaterialParameterNames.CustomVector0, new Vector4(_time, patternSpacing, patternSpeed, brightness));

    }
    /// <summary>
    /// 描画の直前に、輪郭の太さと描く層を渡す。
    /// </summary>
    public override void Render() {

        if (!_shown || _source is not { IsReady: true, Enabled: true } source || Prepare(source) is not { } pass) {

            return;

        }

        // 縁は体の画素の外側だけに描くので、体と同じ奥行きのまま画面効果の前にも後にも置ける。
        // 出してからappearSecondsかけて太さを0から広げる（纏い始め）
        float appear = appearSeconds > 0.0f ? GameMath.SmoothStep(MathF.Min(1.0f, _time / appearSeconds)) : 1.0f;
        pass.SetScreenLayer(OverScreenEffects ? ScreenLayer.Overlay : ScreenLayer.Scene);
        pass.ScreenMarginPixels = widthPixels * appear;
        pass.Enabled = pass.ScreenMarginPixels > 0.0f;

    }
    /// <summary>
    /// 借りたパスを返す。
    /// </summary>
    public override void OnDestroy() {

        if (_source is not null && _pass is not null) {

            _source.Passes.Remove(_pass);

        }
        _pass = null;

    }

    /// <summary>
    /// 指定された4色で輪郭を出す。
    /// </summary>
    /// <param name="first">最初の色</param>
    /// <param name="second">2番目の色</param>
    /// <param name="third">3番目の色</param>
    /// <param name="fourth">最後の色</param>
    internal void Show(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth) {

        _material?.SetVector4(MaterialParameterNames.DiffuseColor, new Vector4(first, 1.0f));
        _material?.SetVector4(MaterialParameterNames.CustomVector1, new Vector4(second, 1.0f));
        _material?.SetVector4(MaterialParameterNames.CustomVector2, new Vector4(third, 1.0f));
        _material?.SetVector4(MaterialParameterNames.CustomVector3, new Vector4(fourth, 1.0f));
        _shown = true;
        _time = 0.0f;

    }
    /// <summary>
    /// 輪郭を消す。
    /// </summary>
    internal void Hide() {

        _shown = false;
        if (_pass is not null) {

            _pass.Enabled = false;

        }

    }

    /// <summary>
    /// 元のモデルの準備ができたら、重ねて描くパスを一度だけ借りる。ロード中のUpdateから呼ぶ。
    /// </summary>
    /// <param name="source">元のモデル</param>
    /// <returns>準備できたパス。まだならnull</returns>
    private ModelPass? Prepare(RiggedModelRenderer source) {

        if (_pass is not null || _material is null) {

            return _pass;

        }

        // 材質のNative資源を先に作り、初めて表示した時に止まらないようにする。
        _material.Bind(Core);
        _material.PrepareForModelScreen(Core);
        _pass = source.Passes.Add();
        _pass.Material = _material;
        _pass.DrawOrder = OutlineDrawOrder;
        return _pass;

    }

}
