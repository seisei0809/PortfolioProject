using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じObjectのボスへ演出状態を提供する。有効な部品だけを戦闘の進行に接続する。
/// </summary>
public abstract class BossSequence : Component, IBossSequence {

    /// <summary>
    /// GameObjectと部品の両方が有効なら演出を選択できる。
    /// </summary>
    bool IBossSequence.CanRun => Enabled && GameObject.ActiveInHierarchy;
    /// <summary>
    /// 共通の状態機械へ渡す演出状態を取得する。
    /// </summary>
    IBossState IBossSequence.State => State;
    /// <summary>
    /// 演出部品が所有する状態を取得する。
    /// </summary>
    internal abstract IBossState State { get; }

}
