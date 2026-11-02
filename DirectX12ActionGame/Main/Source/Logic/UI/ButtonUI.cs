using System.Numerics;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Application;

/// <summary>
/// Buttonの状態を受け取り、文字と選択ラインを滑らかに更新する。
/// </summary>
internal sealed class ButtonUI : IDisposable {

    /// <summary>
    /// 表示の元となる選択と決定の部品を保持する。
    /// </summary>
    private readonly Button button;
    /// <summary>
    /// 項目の文字を保持する。
    /// </summary>
    private readonly TextRenderer label;
    /// <summary>
    /// 項目の背景を保持する。
    /// </summary>
    private readonly SpriteRenderer background;
    /// <summary>
    /// 選択中に伸ばす下線を保持する。
    /// </summary>
    private readonly SpriteRenderer line;
    /// <summary>
    /// 親の中央からの文字の基準Offsetを保持する。
    /// </summary>
    private readonly Vector2 labelOffset;
    /// <summary>
    /// Sceneで指定した背景の高さを保持する。
    /// </summary>
    private readonly float height;
    /// <summary>
    /// Sceneで指定した下線の太さを保持する。
    /// </summary>
    private readonly float lineHeight;
    /// <summary>
    /// Object群の表示切替先を保持する。
    /// </summary>
    private readonly MenuCanvas canvas;
    /// <summary>
    /// Scene内のボタンの識別名を保持する。
    /// </summary>
    private readonly string key;
    /// <summary>
    /// 選択の強さを保持する。
    /// </summary>
    private float focus;
    /// <summary>
    /// 項目の表示幅を保持する。
    /// </summary>
    private float width = 440.0f;
    /// <summary>
    /// 選択中の下線の色（RGBA）を保持する。Aは選択の強さに掛ける。
    /// </summary>
    private Vector4 accent = Vector4.One;
    /// <summary>
    /// 選択中に文字を右へずらす量を保持する。
    /// </summary>
    private float indent = 8.0f;
    /// <summary>
    /// 文字を中央へ固定するかを保持する。
    /// </summary>
    private bool centerCaption;

    /// <summary>
    /// 表示と独立したButtonを取得する。
    /// </summary>
    internal Button Button => button;
    /// <summary>
    /// 項目の見出しを取得または設定する。
    /// </summary>
    internal string Caption { get => label.Text; set => label.Text = value; }
    /// <summary>
    /// ボタンの表示部品をObject単位で切り替える。
    /// </summary>
    internal bool Visible {

        set {

            canvas.SetActive(key + ".Background", value);
            canvas.SetActive(key + ".Line", value);
            canvas.SetActive(key + ".Label", value);

        }

    }
    /// <summary>
    /// 中央配置のボタンでは文字を幅の中心へ固定するかを取得または設定する。
    /// </summary>
    internal bool CenterCaption { get => centerCaption; set { centerCaption = value; ApplyLayout(); } }
    /// <summary>
    /// 項目の表示幅を取得または設定する。
    /// </summary>
    internal float Width { get => width; set { width = MathF.Max(1.0f, value); ApplyLayout(); } }
    /// <summary>
    /// 選択中の下線の色（RGBA）を取得または設定する。既定は白で、タイトルと同じ見え方になる。
    /// </summary>
    internal Vector4 Accent { get => accent; set { accent = value; ApplyLayout(); } }
    /// <summary>
    /// 選択中に文字を右へずらす量（px）を取得または設定する。既定は8px。
    /// </summary>
    internal float Indent { get => indent; set { indent = value; ApplyLayout(); } }
    /// <summary>
    /// 配置済みの表示を取得し、Buttonの状態変更へ接続する。
    /// </summary>
    /// <param name="canvas">表示を所有する画面</param>
    /// <param name="button">入力と状態の部品</param>
    /// <param name="key">Scene内のボタンの識別名</param>
    internal ButtonUI(MenuCanvas canvas, Button button, string key) {

        this.button = button;
        this.canvas = canvas;
        this.key = key;
        background = canvas.Rectangle(key + ".Background");
        line = canvas.Rectangle(key + ".Line");
        label = canvas.Text(key + ".Label");
        labelOffset = label.Position;
        width = background.Size.X;
        height = background.Size.Y;
        lineHeight = line.Size.Y;
        centerCaption = label.Alignment == TextHorizontalAlignment.Center;
        accent = line.Color;
        button.Changed += Refresh;
        Refresh();

    }
    /// <summary>
    /// 選択ラインと文字位置を実時間で変化させる。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal void Update(float deltaSeconds) {

        focus += ((button.Selected ? 1.0f : 0.0f) - focus) * (GameMath.ExpBlend(14.0f, deltaSeconds));
        ApplyLayout();

    }
    /// <summary>
    /// 現在の配置と選択強度を、生成直後や設定変更時にも表示へ反映する。
    /// </summary>
    private void ApplyLayout() {

        background.Size = new Vector2(width, height);
        background.Color = new Vector4(1, 1, 1, focus * 0.1f);
        line.Size = new Vector2(1 + focus * (width - 1), lineHeight);
        line.Color = new Vector4(accent.X, accent.Y, accent.Z, focus * accent.W);
        label.Alignment = CenterCaption ? TextHorizontalAlignment.Center : TextHorizontalAlignment.Left;
        label.Position = new Vector2(CenterCaption ? 0 : labelOffset.X + focus * indent, labelOffset.Y);

    }
    /// <summary>
    /// 状態の通知から文字色を反映する。
    /// </summary>
    private void Refresh() {

        label.Color = button.Enabled ? Vector4.One : new Vector4(1, 1, 1, 0.5f);
        ApplyLayout();

    }
    /// <summary>
    /// Buttonへの購読を解除する。
    /// </summary>
    public void Dispose() {

        button.Changed -= Refresh;

    }

}
