using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 親の矩形、アンカー、ピボットからUIの配置を求める。描画やボタン操作は持たない。
/// </summary>
[SceneComponent("RectTransform")]
public sealed class RectTransform : Component {

    /// <summary>
    /// 同じScene内で配置の基準となる親Objectを保持する。nullなら画面を基準にする。
    /// </summary>
    [SerializeField]
    private GameObject? parent = null;
    /// <summary>
    /// 親の矩形内で伸縮領域の左上となる割合を保持する。
    /// </summary>
    [SerializeField]
    private float[] anchorMin = [0.0f, 0.0f];
    /// <summary>
    /// 親の矩形内で伸縮領域の右下となる割合を保持する。同値なら固定アンカー。
    /// </summary>
    [SerializeField]
    private float[] anchorMax = [0.0f, 0.0f];
    /// <summary>
    /// 自身の矩形内で位置の基準となる割合を保持する。左上が0、右下が1。
    /// </summary>
    [SerializeField]
    private float[] pivot = [0.0f, 0.0f];
    /// <summary>
    /// アンカーからピボットをずらす基準解像度上の距離を保持する。
    /// </summary>
    [SerializeField]
    private float[] position = [0.0f, 0.0f];
    /// <summary>
    /// アンカー間の距離へ加える幅と高さを保持する。固定アンカーでは実寸になる。
    /// </summary>
    [SerializeField]
    private float[] sizeDelta = [0.0f, 0.0f];

    /// <summary>
    /// 検証済みの親の配置部品を保持する。
    /// </summary>
    private RectTransform? parentRect;

    /// <summary>
    /// 親の配置部品を取得する。
    /// </summary>
    public RectTransform? Parent => parentRect;
    /// <summary>
    /// アンカーからピボットまでの距離を取得または設定する。
    /// </summary>
    public Vector2 Position { get => Read(position); set => Write(position, value, nameof(Position)); }
    /// <summary>
    /// アンカー間へ加算する寸法を取得または設定する。
    /// </summary>
    public Vector2 SizeDelta { get => Read(sizeDelta); set => Write(sizeDelta, value, nameof(SizeDelta)); }
    /// <summary>
    /// 左上のアンカーを取得する。
    /// </summary>
    public Vector2 AnchorMin => Read(anchorMin);
    /// <summary>
    /// 右下のアンカーを取得する。
    /// </summary>
    public Vector2 AnchorMax => Read(anchorMax);
    /// <summary>
    /// 自身のピボットを取得または設定する。
    /// </summary>
    public Vector2 Pivot {

        get => Read(pivot);
        set {

            ValidateRatio(value, nameof(Pivot));
            Write(pivot, value, nameof(Pivot));

        }

    }
    /// <summary>
    /// 動的に追加した配置も、開始時に親と有効状態を接続する。
    /// </summary>
    public override void Start() => InitializeHierarchy();
    /// <summary>
    /// Scene読込後、非表示のObjectも含めて設定と親参照を検証する。
    /// </summary>
    internal void InitializeHierarchy() {

        ValidateVector(anchorMin, nameof(anchorMin));
        ValidateVector(anchorMax, nameof(anchorMax));
        ValidateVector(pivot, nameof(pivot));
        ValidateVector(position, nameof(position));
        ValidateVector(sizeDelta, nameof(sizeDelta));
        SetAnchors(Read(anchorMin), Read(anchorMax));
        ValidateRatio(Read(pivot), nameof(pivot));
        SetParent(parent is null ? null : parent.GetComponent<RectTransform>()
            ?? throw new InvalidDataException($"UIの親'{parent.Id}'にはRectTransformが必要です。"));

    }
    /// <summary>
    /// 親を接続する。別Scene、自身、子孫を親にする指定は拒否する。
    /// </summary>
    /// <param name="value">新しい親。nullなら画面へ配置する</param>
    public void SetParent(RectTransform? value) {

        if (value is not null && (value == this || value.GameObject.Scene != GameObject.Scene)) {

            throw new InvalidDataException("UIの親には同じSceneにある別のRectTransformを指定してください。");

        }
        // GameObject側で循環も検査し、親の無効化を子のLifecycleへ伝える。
        GameObject.SetHierarchyParent(value?.GameObject);
        parentRect = value;
        parent = value?.GameObject;

    }
    /// <summary>
    /// 親の矩形内のアンカー範囲を設定する。位置と寸法の加算値は保持する。
    /// </summary>
    /// <param name="minimum">左上の割合</param>
    /// <param name="maximum">右下の割合</param>
    public void SetAnchors(Vector2 minimum, Vector2 maximum) {

        ValidateRatio(minimum, nameof(minimum));
        ValidateRatio(maximum, nameof(maximum));
        if (minimum.X > maximum.X || minimum.Y > maximum.Y) {

            throw new InvalidDataException("UIのanchorMinはanchorMax以下にしてください。");

        }
        Write(anchorMin, minimum, nameof(minimum));
        Write(anchorMax, maximum, nameof(maximum));

    }
    /// <summary>
    /// 親から順に配置を解決する。毎回現在値を読むため、更新順や前Frameの矩形に依存しない。
    /// </summary>
    /// <param name="board">基準解像度を持つ画面</param>
    /// <returns>基準解像度上の左上と大きさ</returns>
    public UIRect Resolve(UIBoard board) {

        ArgumentValidation.NotNull(board);
        UIRect basis = parentRect?.Resolve(board)
            ?? new UIRect(Vector2.Zero, new Vector2(board.ReferenceWidth, board.ReferenceHeight));
        Vector2 minimum = AnchorMin * basis.Size;
        Vector2 maximum = AnchorMax * basis.Size;
        Vector2 size = Vector2.Max(Vector2.Zero, maximum - minimum + SizeDelta);
        Vector2 reference = minimum + (maximum - minimum) * Pivot;
        return new UIRect(basis.Position + reference + Position - size * Pivot, size);

    }
    /// <summary>
    /// アンカーとピボットを保ち、現在の親に対する実寸を変更する。
    /// </summary>
    /// <param name="size">基準解像度上の幅と高さ</param>
    /// <param name="board">基準解像度を持つ画面</param>
    public void SetSize(Vector2 size, UIBoard board) {

        ArgumentValidation.NotNull(board);
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X < 0 || size.Y < 0) {

            throw new ArgumentOutOfRangeException(nameof(size), "指定された値が許容範囲外です。");

        }
        Vector2 parentSize = parentRect?.Resolve(board).Size
            ?? new Vector2(board.ReferenceWidth, board.ReferenceHeight);
        SizeDelta = size - (AnchorMax - AnchorMin) * parentSize;

    }
    /// <summary>
    /// 未開始の複製へ配置値だけをコピーする。親は生成先で接続する。
    /// </summary>
    /// <param name="source">見本の配置</param>
    internal void CopyConfigurationFrom(RectTransform source) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("配置の設定はStartより前にコピーしてください。");

        }
        anchorMin = (float[])source.anchorMin.Clone();
        anchorMax = (float[])source.anchorMax.Clone();
        pivot = (float[])source.pivot.Clone();
        position = (float[])source.position.Clone();
        sizeDelta = (float[])source.sizeDelta.Clone();
        Enabled = source.Enabled;

    }
    /// <summary>
    /// 配列から座標を読み取る。
    /// </summary>
    /// <param name="value">検証済みの2成分</param>
    /// <returns>座標</returns>
    private static Vector2 Read(float[] value) => new(value[0], value[1]);
    /// <summary>
    /// 有限な座標だけを保存する。
    /// </summary>
    /// <param name="target">保存先</param>
    /// <param name="value">新しい座標</param>
    /// <param name="name">不正値の項目名</param>
    private static void Write(float[] target, Vector2 value, string name) {

        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y)) {

            throw new ArgumentOutOfRangeException(name, "指定された値が許容範囲外です。");

        }
        target[0] = value.X;
        target[1] = value.Y;

    }
    /// <summary>
    /// JSONから受けた座標の成分数と有限値を検証する。
    /// </summary>
    /// <param name="value">座標配列</param>
    /// <param name="name">項目名</param>
    private static void ValidateVector(float[] value, string name) {

        if (value is null || value.Length != 2 || value.Any(number => !float.IsFinite(number))) {

            throw new InvalidDataException($"RectTransform.{name}には二つの有限値を指定してください。");

        }

    }
    /// <summary>
    /// アンカーとピボットを親または自身の0から1の範囲に制限する。
    /// </summary>
    /// <param name="value">割合</param>
    /// <param name="name">項目名</param>
    private static void ValidateRatio(Vector2 value, string name) {

        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y)
            || value.X < 0 || value.X > 1 || value.Y < 0 || value.Y > 1) {

            throw new InvalidDataException($"RectTransform.{name}は0から1の範囲で指定してください。");

        }

    }

}
