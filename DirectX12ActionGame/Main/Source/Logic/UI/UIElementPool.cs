using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 非表示のUI見本から描画専用の親子を複製し、所有するInstanceをまとめて解放する。
/// </summary>
internal sealed class UIElementPool : IDisposable {

    /// <summary>
    /// 複製元の非表示階層を保持する。
    /// </summary>
    private readonly GameObject template;
    /// <summary>
    /// 複製を配置する親を保持する。
    /// </summary>
    private readonly RectTransform parent;
    /// <summary>
    /// このPoolだけが所有する複製のRootを保持する。
    /// </summary>
    private readonly List<GameObject> items = [];
    /// <summary>
    /// 削除した番号を再使用せず、生成IDを一意にする連番を保持する。
    /// </summary>
    private int nextId;

    /// <summary>
    /// 生成済みの表示を取得する。
    /// </summary>
    internal IReadOnlyList<GameObject> Items => items;

    /// <summary>
    /// 所有分だけを解放する。親やSceneによる削除後の呼出しも許可する。
    /// </summary>
    public void Dispose() {

        List<Exception> failures = [];
        foreach (GameObject item in items) {

            try {

                item.Scene?.RemoveGameObject(item);

            }
            catch (Exception exception) {

                failures.Add(exception);

            }

        }
        items.Clear();
        if (failures.Count > 0) {

            throw new AggregateException("UIの複製の解放に失敗しました。", failures);

        }

    }
    /// <summary>
    /// 同じSceneの見本と配置先を受け取り、複製可能な描画部品だけか検証する。
    /// </summary>
    /// <param name="template">Activeがfalseの見本</param>
    /// <param name="parent">生成する表示の配置先</param>
    internal UIElementPool(GameObject template, RectTransform parent) {

        if (template.Active || template.Scene is null || template.Scene != parent.GameObject.Scene) {

            throw new InvalidDataException("UIのひな形は複製先のSceneに置き、無効にしてください。");

        }
        Validate(template);
        this.template = template;
        this.parent = parent;

    }
    /// <summary>
    /// 必要な表示を一つ複製する。個別の設定を終えてからLifecycleを開始する。
    /// </summary>
    /// <param name="configure">Instance固有の素材などを開始前に設定する処理</param>
    /// <returns>生成した表示のRoot</returns>
    internal GameObject Add(Action<GameObject>? configure = null) {

        string id = template.Id + "/instances/" + nextId++;
        GameObject item = Copy(template, parent, id);
        try {

            configure?.Invoke(item);
            items.Add(item);
            item.Active = true;
            return item;

        }
        catch {

            items.Remove(item);
            item.Scene?.RemoveGameObject(item);
            throw;

        }

    }
    /// <summary>
    /// 個数が変わったときだけ増減し、毎Frameの再生成を避ける。
    /// </summary>
    /// <param name="count">必要な個数。0ならすべて解放する</param>
    internal void SetCount(int count) {

        ArgumentValidation.Nonnegative(count);
        while (items.Count > count) {

            GameObject item = items[^1];
            items.RemoveAt(items.Count - 1);
            item.Scene?.RemoveGameObject(item);

        }
        while (items.Count < count) {

            Add();

        }

    }
    /// <summary>
    /// 見本に通常の描画・配置以外のComponentがあれば、黙って欠落させず拒否する。
    /// </summary>
    /// <param name="source">検証する見本の階層</param>
    private static void Validate(GameObject source) {

        if (source.GetComponents<RectTransform>().Count() != 1
            || source.Components.Any(part => part is not (RectTransform or SpriteRenderer or TextRenderer))) {

            throw new InvalidDataException($"UIのひな形'{source.Id}'にはRectTransformを一つと描画部品だけを付けてください。");

        }
        foreach (GameObject child in source.Children) {

            Validate(child);

        }

    }
    /// <summary>
    /// 非表示のまま配置・描画設定と子を複製し、開始前に親を接続する。
    /// </summary>
    /// <param name="source">複製元</param>
    /// <param name="destination">配置先の親</param>
    /// <param name="id">一意の生成ID</param>
    /// <returns>まだRootが非表示のInstance</returns>
    private static GameObject Copy(GameObject source, RectTransform destination, string id) {

        Scene scene = destination.GameObject.Scene!;
        GameObject result = new GameObject.Builder().WithName(source.Name).WithId(id).Build();
        result.Active = false;
        RectTransform layout = result.AddComponent<RectTransform>(part => part.CopyConfigurationFrom(source.GetComponent<RectTransform>()!));
        foreach (Component component in source.Components) {

            if (component is SpriteRenderer sprite) {

                result.AddComponent<SpriteRenderer>(part => part.CopyConfigurationFrom(sprite));

            }
            else if (component is TextRenderer text) {

                result.AddComponent<TextRenderer>(part => part.CopyConfigurationFrom(text));

            }

        }
        scene.AddGameObject(result);
        try {

            layout.SetParent(destination);
            int childIndex = 0;
            foreach (GameObject child in source.Children) {

                GameObject copy = Copy(child, layout, id + "/" + childIndex++);
                copy.Active = child.Active;

            }
            return result;

        }
        catch {

            scene.RemoveGameObject(result);
            throw;

        }

    }

}
