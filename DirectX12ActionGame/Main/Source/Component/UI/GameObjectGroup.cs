using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 指定したGameObjectをまとめて有効・無効にし、再表示時は各Objectの元のActiveを戻す。
/// </summary>
[SceneComponent("GameObjectGroup")]
public class GameObjectGroup : Component {

    /// <summary>
    /// 同じScene内の所属ObjectのIDを保持する。
    /// </summary>
    [SerializeField]
    private string[] objects = [];

    /// <summary>
    /// 所属Objectと、グループを無効にする前のActiveを保持する。
    /// </summary>
    private readonly Dictionary<GameObject, bool> members = [];
    /// <summary>
    /// 所属Objectへ最後に反映したグループの有効状態を保持する。
    /// </summary>
    private bool active = true;
    /// <summary>
    /// 非表示のまま参照を解決済みかを保持する。
    /// </summary>
    private bool initialized;

    /// <summary>
    /// 参照解決済みの所属Objectを取得する。
    /// </summary>
    public IReadOnlyCollection<GameObject> Members {

        get {

            Initialize();
            return members.Keys;

        }

    }

    /// <summary>
    /// SceneのID参照を解決して所属Objectを登録する。
    /// </summary>
    public override void Start() {

        Initialize();
        Apply(GameObject.ActiveInHierarchy && Enabled);

    }
    /// <summary>
    /// 非表示で開始するグループも、Scene読込後に所属参照を解決する。
    /// </summary>
    public void Initialize() {

        if (initialized) {

            return;

        }
        foreach (string id in objects) {

            Add(Scene.GameObjects.SingleOrDefault(item => item.Id == id)
                ?? throw new InvalidDataException($"GameObjectGroupから'{id}'を見つけられません。"));

        }
        initialized = true;
        Apply(GameObject.ActiveInHierarchy && Enabled);

    }
    /// <summary>
    /// 所属IDから配置済みObjectを取得する。
    /// </summary>
    /// <param name="id">同じScene内の所属ID</param>
    /// <returns>登録済みのObject</returns>
    public GameObject GetMember(string id) {

        Initialize();
        return members.Keys.SingleOrDefault(member => member.Id == id)
            ?? throw new InvalidDataException($"GameObjectGroup '{GameObject.Id}'に'{id}'が含まれていません。");

    }
    /// <summary>
    /// グループを隠したままでも、個々のObjectの次回表示状態を変更する。
    /// </summary>
    /// <param name="member">登録済みの所属Object</param>
    /// <param name="value">次回表示時に有効にするか</param>
    public void SetMemberActive(GameObject member, bool value) {

        Initialize();
        if (!members.ContainsKey(member)) {

            throw new InvalidOperationException("オブジェクトはこのグループに属していません。");

        }
        members[member] = value;
        member.Active = active && value;
        foreach (GameObjectGroup child in member.GetComponents<GameObjectGroup>()) {

            child.SetActive(member.Active);

        }

    }
    /// <summary>
    /// 全所属Objectの次回表示状態を一括変更する。
    /// </summary>
    /// <param name="value">次回表示時に有効にするか</param>
    public void SetMembersActive(bool value) {

        Initialize();
        foreach (GameObject member in members.Keys.ToArray()) {

            SetMemberActive(member, value);

        }

    }
    /// <summary>
    /// Start前も含め、グループと所属Objectの有効状態を同時に切り替える。
    /// </summary>
    /// <param name="value">グループを有効にするか</param>
    public void SetActive(bool value) {

        Initialize();
        GameObject.Active = value;
        Apply(GameObject.ActiveInHierarchy && Enabled);

    }
    /// <summary>
    /// 動的に生成したObjectを追加し、現在のグループの有効状態へ揃える。
    /// </summary>
    /// <param name="member">同じSceneへ所属するObject</param>
    public void Add(GameObject member) {

        ArgumentValidation.NotNull(member);
        if (member == GameObject || member.Scene != Scene) {

            throw new InvalidOperationException("グループの要素には、同じシーン内の別のオブジェクトを指定してください。");

        }
        if (Scene.GetComponents<GameObjectGroup>().Any(group => group != this && group.members.ContainsKey(member))) {

            throw new InvalidOperationException("一つのGameObjectを複数の有効化グループへ追加できません。");

        }
        // 入れ子のグループが自分へ戻る構成を拒否する。
        if (member.GetComponents<GameObjectGroup>().Any(group => group.Contains(GameObject))) {

            throw new InvalidOperationException("GameObjectGroupを循環して参照することはできません。");

        }
        if (members.TryAdd(member, member.Active) && !active) {

            member.Active = false;

        }

    }
    /// <summary>
    /// グループの有効状態だけを所属Objectへ伝える。
    /// </summary>
    /// <param name="value">グループが有効ならtrue</param>
    protected override void OnActiveStateChanged(bool value) => Apply(value);
    /// <summary>
    /// 入れ子の所属先に指定Objectが含まれているかを調べる。
    /// </summary>
    /// <param name="target">循環を検査するObject</param>
    /// <returns>所属先に含まれていればtrue</returns>
    private bool Contains(GameObject target) => members.ContainsKey(target)
        || members.Keys.SelectMany(item => item.GetComponents<GameObjectGroup>()).Any(group => group.Contains(target));
    /// <summary>
    /// 非表示にする直前の状態を保存し、表示時に復元する。
    /// </summary>
    /// <param name="value">新しいグループの有効状態</param>
    private void Apply(bool value) {

        if (active == value) {

            return;

        }
        active = value;
        foreach (GameObject member in members.Keys.ToArray()) {

            if (!value) {

                members[member] = member.Active;
                member.Active = false;

            }
            else {

                member.Active = members[member];

            }
            foreach (GameObjectGroup child in member.GetComponents<GameObjectGroup>()) {

                child.SetActive(member.Active);

            }

        }

    }

}
