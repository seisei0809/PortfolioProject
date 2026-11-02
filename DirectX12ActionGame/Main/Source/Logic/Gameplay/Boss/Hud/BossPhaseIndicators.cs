using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 敵の段階数に合わせて印を用意し、右端を保って等間隔に並べる。
/// </summary>
internal sealed class BossPhaseIndicators : IDisposable {

    /// <summary>
    /// 塗りと輪郭の見本から生成した表示を保持する。
    /// </summary>
    private readonly UIElementPool pool;
    /// <summary>
    /// Sceneの見本が指定する右端の位置を保持する。
    /// </summary>
    private readonly Vector2 origin;
    /// <summary>
    /// 印どうしの横間隔を保持する。
    /// </summary>
    private readonly float spacing;
    /// <summary>
    /// 個数変更時に解決した塗りと輪郭を保持し、更新中の階層検索を避ける。
    /// </summary>
    private readonly List<(SpriteRenderer Fill, SpriteRenderer Outline)> indicators = [];

    /// <summary>
    /// この段階表示が生成したObjectだけを解放する。
    /// </summary>
    public void Dispose() {

        pool.Dispose();
        indicators.Clear();

    }
    /// <summary>
    /// 見本の親・配置を引き継ぎ、段階表示を生成する準備をする。
    /// </summary>
    /// <param name="template">塗りと子の輪郭を持つ非表示の見本</param>
    /// <param name="spacing">印の中心間隔</param>
    internal BossPhaseIndicators(GameObject template, float spacing) {

        RectTransform layout = template.RequireComponent<RectTransform>("段階表示のひな形にはRectTransformが必要です。");
        template.RequireComponent<SpriteRenderer>("段階表示のひな形には塗り用のSpriteが必要です。");
        template.Children.Single().RequireComponent<SpriteRenderer>("段階表示のひな形には外枠用の子を一つ配置してください。");
        pool = new UIElementPool(template, layout.Parent
            ?? throw new InvalidDataException("段階表示のひな形には配置の基準となる親が必要です。"));
        origin = layout.Position;
        this.spacing = spacing;

    }
    /// <summary>
    /// 必要な数をロード中に準備する。単一HPでは印を生成しない。
    /// </summary>
    /// <param name="count">敵の段階数</param>
    internal void Prepare(int count) {

        pool.SetCount(count > 1 ? count : 0);
        indicators.Clear();
        for (int index = 0; index < pool.Items.Count; ++index) {

            GameObject item = pool.Items[index];
            item.GetComponent<RectTransform>()!.Position = origin
                - new Vector2((pool.Items.Count - 1 - index) * spacing, 0);
            indicators.Add((item.GetComponent<SpriteRenderer>()!, item.Children.Single().GetComponent<SpriteRenderer>()!));

        }

    }
    /// <summary>
    /// 残っている段階を塗り、削った段階を輪郭で示す。
    /// </summary>
    /// <param name="status">敵の現在の表示状態</param>
    internal void Refresh(BossStatusSnapshot status) {

        int count = status.StageCount > 1 ? status.StageCount : 0;
        if (pool.Items.Count != count) {

            Prepare(status.StageCount);

        }
        for (int index = 0; index < indicators.Count; ++index) {

            (SpriteRenderer fill, SpriteRenderer outline) = indicators[index];
            bool remaining = index >= status.StageIndex;
            fill.Visible = status.Visible && remaining;
            outline.Visible = status.Visible && !remaining;

        }

    }

}
