using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Application;

/// <summary>
/// Scene配置済みの画面を参照し、初期状態を揃えてからObject群を表示する。
/// </summary>
internal sealed class MenuCanvas : IDisposable {

    /// <summary>
    /// この画面に所属するObjectの有効状態を保持する。
    /// </summary>
    private readonly GameObjectGroup group;
    /// <summary>
    /// 再表示時にSceneの初期配置へ戻す処理を保持する。
    /// </summary>
    private readonly List<Action> restore = [];

    /// <summary>
    /// 非表示の画面グループを取得する。表示部品は生成しない。
    /// </summary>
    /// <param name="scene">UIを配置した共通Scene</param>
    /// <param name="view">画面グループの名前</param>
    internal MenuCanvas(Scene scene, string view) {

        GameObject root = scene.GameObjects.SingleOrDefault(item => item.Id == "menu-" + view)
            ?? throw new InvalidDataException($"Sceneにはメニューグループ'{view}'が必要です。");
        group = root.RequireComponent<GameObjectGroup>("メニューの表示にはGameObjectGroupが必要です。");
        group.Initialize();
        foreach (GameObject member in group.Members.Prepend(group.GameObject).SelectMany(EnumerateHierarchy).Distinct()) {

            if (member.GetComponent<RectTransform>() is { } layout) {

                Vector2 position = layout.Position;
                Vector2 delta = layout.SizeDelta;
                Vector2 minimum = layout.AnchorMin;
                Vector2 maximum = layout.AnchorMax;
                Vector2 pivot = layout.Pivot;
                restore.Add(() => { layout.SetAnchors(minimum, maximum); layout.Pivot = pivot; layout.Position = position; layout.SizeDelta = delta; });

            }
            foreach (SpriteRenderer sprite in member.GetComponents<SpriteRenderer>()) {

                var color = sprite.Color;
                bool visible = sprite.Visible;
                restore.Add(() => { sprite.Color = color; sprite.Visible = visible; });

            }
            foreach (TextRenderer text in member.GetComponents<TextRenderer>()) {

                string caption = text.Text;
                var color = text.Color;
                float size = text.FontSize;
                bool visible = text.Visible;
                restore.Add(() => { text.Text = caption; text.Color = color; text.FontSize = size; text.Visible = visible; });

            }

        }
        Reset();

    }
    /// <summary>
    /// 表示グループの所属先から、配置の子孫も含めた復元対象を列挙する。
    /// </summary>
    /// <param name="root">列挙を始めるObject</param>
    /// <returns>自身とすべての子孫</returns>
    private static IEnumerable<GameObject> EnumerateHierarchy(GameObject root) {

        yield return root;
        foreach (GameObject child in root.Children) {

            foreach (GameObject descendant in EnumerateHierarchy(child)) {

                yield return descendant;

            }

        }

    }
    /// <summary>
    /// 所属Objectを取得し、画面表示時に有効にする。
    /// </summary>
    /// <param name="key">グループ内の表示名</param>
    /// <returns>Sceneに配置済みのObject</returns>
    internal GameObject Object(string key) {

        GameObject owner = group.GetMember(group.GameObject.Id + "/" + key);
        group.SetMemberActive(owner, true);
        return owner;

    }
    /// <summary>
    /// Sceneに配置済みの矩形表示を取得する。
    /// </summary>
    /// <param name="key">グループ内の表示名</param>
    /// <returns>更新対象の矩形</returns>
    internal SpriteRenderer Rectangle(string key) => Object(key).RequireComponent<SpriteRenderer>($"メニューのSprite '{key}'がありません。");
    /// <summary>
    /// Sceneに配置済みの文字表示を取得する。
    /// </summary>
    /// <param name="key">グループ内の表示名</param>
    /// <returns>更新対象の文字</returns>
    internal TextRenderer Text(string key) => Object(key).RequireComponent<TextRenderer>($"メニューのテキスト'{key}'がありません。");
    /// <summary>
    /// Sceneに配置済みの矩形の配置を、表示を切り替えずに取得する。
    /// </summary>
    /// <param name="key">グループ内の表示名</param>
    /// <returns>位置と大きさを持つ配置</returns>
    internal RectTransform Layout(string key) => group.GetMember(group.GameObject.Id + "/" + key).RequireComponent<RectTransform>($"メニューの配置'{key}'がありません。");
    /// <summary>
    /// 画面全体を表示し、設定済みの所属状態を復元する。
    /// </summary>
    internal void Show() => group.SetActive(true);
    /// <summary>
    /// 非表示のままSceneの配置と色へ戻し、次の画面開始に備える。
    /// </summary>
    internal void Reset() {

        group.SetActive(false);
        group.SetMembersActive(false);
        foreach (Action reset in restore) {

            reset();

        }

    }
    /// <summary>
    /// 個々の表示を、画面が隠れている間も切り替える。
    /// </summary>
    /// <param name="key">グループ内の表示名</param>
    /// <param name="value">表示するならtrue</param>
    internal void SetActive(string key, bool value) => group.SetMemberActive(group.GetMember(group.GameObject.Id + "/" + key), value);
    /// <summary>
    /// 値だけを更新し、配置済みの結果行を表示する。
    /// </summary>
    /// <param name="key">結果行の識別名</param>
    /// <param name="value">今回の結果の値</param>
    internal void DetailRow(string key, string value) {

        Text(key + ".Label");
        Text(key + ".Value").Text = value;
        Rectangle(key + ".Rule");

    }
    /// <summary>
    /// Objectを削除せず、画面全体を非表示にする。
    /// </summary>
    public void Dispose() => group.SetActive(false);

}
