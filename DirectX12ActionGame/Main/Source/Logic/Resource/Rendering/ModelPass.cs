using Seisei3DActionGame.Framework;
using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 同じModelを1回描く「パス」の設定。番号0が本体で、1以降は同じ姿勢のまま別のMaterial・レイヤー・順番・位置のずれで重ねて描く。
/// 輪郭・強調・遮られた人物のシルエットなどは、写しのModelを作らずにパスとして描く。値を変えると描画側へすぐ渡る。
/// </summary>
public sealed class ModelPass {

    /// <summary>
    /// このパスを持つ一覧を保持する。値の変更を描画側へ渡す。
    /// </summary>
    private readonly ModelPassSet _owner;
    /// <summary>
    /// 描くかを保持する。本体（番号0）はModelの有効・無効に従う。
    /// </summary>
    private bool _enabled;
    /// <summary>
    /// このパスが属するレイヤーを保持する。0ならModelのレイヤー。
    /// </summary>
    private uint _layers;
    /// <summary>
    /// 不透明の時に深度を書くかを保持する。
    /// </summary>
    private bool _writesDepth = true;
    /// <summary>
    /// 不透明の段の後に描く順番を保持する。0が通常。
    /// </summary>
    private int _drawOrder;
    /// <summary>
    /// 全Slotへ使うMaterialを保持する。nullならSlotごとの既定のMaterial。
    /// </summary>
    private Material? _material;
    /// <summary>
    /// 色とAlphaの上書きを保持する。nullなら上書きしない。
    /// </summary>
    private Vector4? _tint;
    /// <summary>
    /// 色を上書きする時の合成方法を保持する。
    /// </summary>
    private MaterialBlendMode _tintBlendMode = MaterialBlendMode.Opaque;
    /// <summary>
    /// World位置のずれを保持する。
    /// </summary>
    private Vector3 _offset;
    /// <summary>
    /// 基準点を中心にした拡大率を保持する。
    /// </summary>
    private float _scale = 1.0f;
    /// <summary>
    /// 拡大の基準点（World位置）を保持する。
    /// </summary>
    private Vector3 _anchor;
    /// <summary>
    /// 縁の太さ（画面のPixel）を保持する。
    /// </summary>
    private float _screenMarginPixels;
    /// <summary>
    /// このパスで描かない元Slot名を保持する。
    /// </summary>
    private IReadOnlyList<string> _hiddenSourceSlots = [];
    /// <summary>
    /// 描画の準備を済ませたMaterialを保持する。位置のずれを毎Frame変えても、準備をやり直さない。
    /// </summary>
    private Material? _preparedMaterial;

    /// <summary>
    /// パスの番号を取得する。0が本体。
    /// </summary>
    public uint Index { get; }
    /// <summary>
    /// 描くかを取得または設定する。本体（番号0）はModelの有効・無効に従い、この値は使わない。
    /// </summary>
    public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }
    /// <summary>
    /// このパスが属するレイヤー（GameLayersのビットの組）を取得または設定する。0ならModelのレイヤー。
    /// 描画パイプラインはレイヤーで描くパスを選ぶので、別のレイヤーにすると別の時点（例：画面効果の後）で描ける。
    /// </summary>
    public LayerMask Layers { get => _layers; set => Set(ref _layers, value.Bits); }
    /// <summary>
    /// 不透明の時に深度を書くかを取得または設定する。falseなら半透明と同じく深度を書かずに奥から順に描き、深度テストだけ行う。
    /// </summary>
    public bool WritesDepth { get => _writesDepth; set => Set(ref _writesDepth, value); }
    /// <summary>
    /// 不透明の段の後に描く順番を取得または設定する。0が通常。0以外は全ての不透明面の後に小さい順に描き、半透明でも霧より前に描く。
    /// 輪郭の写しのように深度を書かない半透明を先の順番、それで覆う本体を後の順番にすると、写しを本体で覆える。
    /// </summary>
    public int DrawOrder { get => _drawOrder; set => Set(ref _drawOrder, value); }
    /// <summary>
    /// 全Slotへ使うMaterialを取得または設定する。nullならSlotごとの既定のMaterial。
    /// </summary>
    public Material? Material { get => _material; set => Set(ref _material, value); }
    /// <summary>
    /// 色とAlphaの上書きを取得する。nullなら上書きしない。
    /// </summary>
    public Vector4? Tint => _tint;
    /// <summary>
    /// 色を上書きする時の合成方法を取得する。
    /// </summary>
    public MaterialBlendMode TintBlendMode => _tintBlendMode;
    /// <summary>
    /// World位置のずれを取得する。
    /// </summary>
    public Vector3 Offset => _offset;
    /// <summary>
    /// 基準点を中心にした拡大率を取得する。
    /// </summary>
    public float Scale => _scale;
    /// <summary>
    /// 拡大の基準点（World位置）を取得する。
    /// </summary>
    public Vector3 Anchor => _anchor;
    /// <summary>
    /// 体の外側に描く縁の太さ（画面のPixel、0〜8）を取得または設定する。0なら通常の描画、0より大きければMaterialの色で縁だけを描く。
    /// </summary>
    public float ScreenMarginPixels { get => _screenMarginPixels; set => Set(ref _screenMarginPixels, value); }
    /// <summary>
    /// このパスで描かない元Slot名を取得する。
    /// </summary>
    public IReadOnlyList<string> HiddenSourceSlots => _hiddenSourceSlots;
    /// <summary>
    /// 既定の値のままかを取得する。既定の本体のパスはInstancingのModelでも描画側へ渡さずに済む。
    /// </summary>
    internal bool IsDefault => !_enabled && _layers == 0 && _writesDepth && _drawOrder == 0 && _material is null &&
        _tint is null && _offset == Vector3.Zero && _scale == 1.0f && _anchor == Vector3.Zero && _screenMarginPixels == 0.0f && _hiddenSourceSlots.Count == 0;

    /// <summary>
    /// 一覧と番号を受け取る。
    /// </summary>
    /// <param name="owner">このパスを持つ一覧</param>
    /// <param name="index">パスの番号</param>
    internal ModelPass(ModelPassSet owner, uint index) {

        _owner = owner;
        Index = index;

    }

    /// <summary>
    /// 色とAlphaを上書きする。nullで上書きをやめる。
    /// </summary>
    /// <param name="tint">RGB倍率とAlpha倍率</param>
    /// <param name="blendMode">合成方法</param>
    public void SetTint(Vector4? tint, MaterialBlendMode blendMode) {

        if (_tint == tint && _tintBlendMode == blendMode) {

            return;

        }
        _tint = tint;
        _tintBlendMode = blendMode;
        _owner.Apply(this);

    }
    /// <summary>
    /// 基準点を中心にした拡大と位置のずれを設定する（同じ姿勢のまま少しずらして重ねる）。
    /// </summary>
    /// <param name="offset">World位置のずれ</param>
    /// <param name="scale">拡大率</param>
    /// <param name="anchor">拡大の基準点（World位置）</param>
    public void SetPlacement(Vector3 offset, float scale, Vector3 anchor) {

        if (!float.IsFinite(scale) || scale <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(scale), "パスの拡大率には0より大きい有限値を指定してください。");

        }
        if (_offset == offset && _scale == scale && _anchor == anchor) {

            return;

        }
        _offset = offset;
        _scale = scale;
        _anchor = anchor;
        _owner.Apply(this);

    }
    /// <summary>
    /// このパスで描かない元Slotを設定する。空の一覧で解除する。
    /// </summary>
    /// <param name="slots">描かない元Slot名</param>
    public void SetHiddenSourceSlots(IReadOnlyList<string> slots) {

        ArgumentValidation.NotNull(slots);
        if (slots.Any(slot => string.IsNullOrWhiteSpace(slot) || slot.Contains('\0'))) {

            throw new ArgumentException("描かないスロット名は空にせず、NUL文字を含めないでください。", nameof(slots));

        }
        _hiddenSourceSlots = [.. slots];
        _owner.ApplyHiddenSourceSlots(this);

    }
    /// <summary>
    /// 値を変えて描画側へ渡す。同じ値なら何もしない。
    /// </summary>
    /// <typeparam name="T">値の型</typeparam>
    /// <param name="field">変える欄</param>
    /// <param name="value">新しい値</param>
    private void Set<T>(ref T field, T value) {

        if (EqualityComparer<T>.Default.Equals(field, value)) {

            return;

        }
        field = value;
        _owner.Apply(this);

    }
    /// <summary>
    /// 描画側へ渡すパスの値を作る。Materialは使う前に描画の準備を済ませる。
    /// </summary>
    /// <param name="core">MaterialをBindするCore</param>
    /// <param name="usesSkinning">骨で変形するModelか</param>
    /// <returns>描画側へ渡す値</returns>
    internal unsafe CoreModelPassData ToNative(CoreRuntime core, bool usesSkinning) {

        if (_material is not null && !ReferenceEquals(_material, _preparedMaterial)) {

            _material.PrepareForModel(core, usesSkinning);
            _preparedMaterial = _material;

        }
        NativeMaterial? material = _material?.Bind(core);
        Vector4 tint = _tint ?? Vector4.One;
        CoreModelPassData data = default;
        data.enabled = _enabled ? 1 : 0;
        data.layers = _layers;
        data.writesDepth = _writesDepth ? 1 : 0;
        data.drawOrder = _drawOrder;
        data.material = material is null ? null : material.DangerousHandle;
        data.tintEnabled = _tint is null ? 0 : 1;
        data.tint[0] = tint.X;
        data.tint[1] = tint.Y;
        data.tint[2] = tint.Z;
        data.tint[3] = tint.W;
        data.tintBlendMode = (CoreBlendMode)_tintBlendMode;
        data.offset[0] = _offset.X;
        data.offset[1] = _offset.Y;
        data.offset[2] = _offset.Z;
        data.scale = _scale;
        data.anchor[0] = _anchor.X;
        data.anchor[1] = _anchor.Y;
        data.anchor[2] = _anchor.Z;
        data.screenMarginPixels = _screenMarginPixels;
        return data;

    }

}
