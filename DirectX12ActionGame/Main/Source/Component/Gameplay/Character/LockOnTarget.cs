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
    public Character Character => _character ?? throw new InvalidOperationException("LockOnTarget has not started.");
    /// <summary>
    /// 現在Lock-onできる状態かを取得する。
    /// </summary>
    public bool IsTargetable => _character is not null && IsEffectivelyActive && _character.IsAlive;

    /// <summary>
    /// 同じGameObjectのCharacterを取得する。
    /// </summary>
    public override void Start() {

        _character = GameObject.GetComponent<Character>() ?? throw new InvalidDataException($"{GameObject.Name}: LockOnTarget requires a Character on the same GameObject.");
        CombatRegistry.For(Scene).Add(this);

    }
    /// <summary>
    /// 目印の破棄で登録を解除する。
    /// </summary>
    public override void OnDestroy() => CombatRegistry.For(Scene).Remove(this);

}
