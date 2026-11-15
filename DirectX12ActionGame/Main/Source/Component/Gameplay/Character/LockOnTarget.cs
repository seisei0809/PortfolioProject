using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-onできる敵であることを示す目印Component。同じGameObjectのCharacterを対象にする。
/// </summary>
[SceneComponent("LockOnTarget")]
public sealed class LockOnTarget : Component {

    /// <summary>
    /// 対象のCharacterを保持する。
    /// </summary>
    private Character? _character;

    /// <summary>
    /// 対象のCharacterを取得する。
    /// </summary>
    public Character Character => _character ?? throw new InvalidOperationException("LockOnTargetは開始されていません。");
    /// <summary>
    /// 現在Lock-onできる状態かを取得する。
    /// </summary>
    public bool IsTargetable => _character is not null && IsEffectivelyActive && _character.IsAlive && !Suspended;
    /// <summary>
    /// 演出などで一時的にLock-onの候補から外すかを取得または設定する。trueの間は狙えず、Lock中の相手からも外れる。
    /// </summary>
    internal bool Suspended { get; set; }
    /// <summary>
    /// 同じGameObjectのCharacterを取得する。
    /// </summary>
    public override void Start() {

        _character = GameObject.RequireComponent<Character>($"{GameObject.Name}: LockOnTargetと同じGameObjectへCharacterを付けてください。");
        CombatRegistry.For(Scene).Add(this);

    }
    /// <summary>
    /// 目印の破棄で登録を解除する。
    /// </summary>
    public override void OnDestroy() => CombatRegistry.For(Scene).Remove(this);

}
