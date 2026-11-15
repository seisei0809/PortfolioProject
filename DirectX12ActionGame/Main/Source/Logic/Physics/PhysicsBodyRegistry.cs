using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Physics Bodyの所有者を識別番号で引き、Sceneをまたぐ番号の取り違えを防ぐ。
/// </summary>
internal sealed class PhysicsBodyRegistry {

    /// <summary>
    /// 開始済みBodyの識別番号と所有者を保持する。
    /// </summary>
    private readonly Dictionary<ulong, GameObject> owners = [];
    /// <summary>
    /// 再使用せずに発行する識別番号の末尾を保持する。
    /// </summary>
    private ulong lastId;

    /// <summary>
    /// Bodyを作成する前に所有者を登録する。
    /// </summary>
    /// <param name="owner">Bodyを持つGameObject</param>
    /// <returns>Nativeへ渡す識別番号</returns>
    internal ulong Register(GameObject owner) {

        if (lastId == ulong.MaxValue) {

            throw new InvalidOperationException("物理Bodyの識別番号を発行できません。");

        }
        ulong id = ++lastId;
        owners.Add(id, owner);
        return id;

    }
    /// <summary>
    /// Bodyの解放時に所有者の登録を外す。
    /// </summary>
    /// <param name="id">登録時に受け取った識別番号</param>
    internal void Remove(ulong id) => owners.Remove(id);
    /// <summary>
    /// 命中番号から、まだ登録されている所有者を返す。
    /// </summary>
    /// <param name="id">Nativeが返した命中番号</param>
    /// <returns>所有者。未指定か破棄済みならnull</returns>
    internal GameObject? Resolve(ulong id) => owners.GetValueOrDefault(id);

}
