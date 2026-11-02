using Seisei3DActionGame.Native;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Characterのロード時にTriggerを確保し、攻撃ごとに貸し出す。
/// </summary>
internal sealed class CombatColliderPool : IDisposable {

    /// <summary>
    /// 非使用中のTriggerを形状別に保持する。
    /// </summary>
    private readonly Dictionary<PhysicsShape, Stack<PhysicsTrigger>> _available = [];
    /// <summary>
    /// このPoolが所有する全Triggerを保持する。
    /// </summary>
    private readonly List<PhysicsTrigger> _all = [];
    /// <summary>
    /// 有効な貸し出しを保持する。
    /// </summary>
    private readonly HashSet<CombatColliderLease> _active = [];

    /// <summary>
    /// リセット前の遅延到着を拒否する世代番号を取得する。
    /// </summary>
    internal int Generation { get; private set; }

    /// <summary>
    /// 貸し出しを止めて全Actorを解放する。
    /// </summary>
    public void Dispose() {

        Reset();
        foreach (PhysicsTrigger trigger in _all) {

            trigger.Dispose();

        }
        _all.Clear();
        _available.Clear();

    }

    /// <summary>
    /// ロード中に必要数を確保する。
    /// </summary>
    /// <param name="core">共有するNative Core</param>
    /// <param name="settings">検証済みの設定</param>
    internal CombatColliderPool(CoreRuntime core, CombatColliderSettings settings) {

        try {

            foreach (CombatColliderCapacity pool in settings.Pools) {

                PhysicsShape shape = Enum.Parse<PhysicsShape>(pool.Shape, true);
                Stack<PhysicsTrigger> available = new();
                _available.Add(shape, available);
                for (int index = 0; index < pool.Capacity; ++index) {

                    PhysicsTrigger trigger = PhysicsTrigger.Create(core, shape, settings.Trigger);
                    _all.Add(trigger);
                    available.Push(trigger);

                }

            }

        } catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// 指定形状を借りる。足りない場合は初期設定の不足を通知する。
    /// </summary>
    /// <param name="shape">基本形状</param>
    /// <returns>終了時に返す所有権</returns>
    internal CombatColliderLease Rent(PhysicsShape shape) {

        if (!_available.TryGetValue(shape, out Stack<PhysicsTrigger>? available) || !available.TryPop(out PhysicsTrigger? trigger)) {

            throw new InvalidOperationException($"戦闘用コライダーのプールが不足しています: {shape}。character.combatColliders.poolsの容量を増やしてください。");

        }
        CombatColliderLease lease = new(trigger, () => available.Push(trigger), _active);
        _active.Add(lease);
        return lease;

    }
    /// <summary>
    /// 再戦時は古い貸し出しを無効化してすべて返す。
    /// </summary>
    internal void Reset() {

        ++Generation;
        foreach (CombatColliderLease lease in _active.ToArray()) {

            lease.Dispose();

        }

    }

}

/// <summary>
/// 再戦後の古いCallbackが、再利用したActorを操作しないための貸し出し。
/// </summary>
internal sealed class CombatColliderLease : IDisposable {

    /// <summary>
    /// 使用するNative Triggerを保持する。
    /// </summary>
    private readonly PhysicsTrigger _trigger;
    /// <summary>
    /// Poolへの返却を保持する。
    /// </summary>
    private readonly Action _release;
    /// <summary>
    /// 貸し出し一覧を保持する。
    /// </summary>
    private readonly HashSet<CombatColliderLease> _active;

    /// <summary>
    /// 貸し出しがまだ有効かを取得する。
    /// </summary>
    internal bool IsActive { get; private set; } = true;
    /// <summary>
    /// 有効な期間だけ形状を取得する。
    /// </summary>
    internal PhysicsTrigger Trigger => IsActive ? _trigger : throw new ObjectDisposedException(nameof(CombatColliderLease), "このオブジェクトはすでに破棄されています。");

    /// <summary>
    /// 一度だけActorを無効化して返す。
    /// </summary>
    public void Dispose() {

        if (!IsActive) {

            return;

        }
        IsActive = false;
        _trigger.SetEnabled(false);
        _active.Remove(this);
        _release();

    }

    /// <summary>
    /// 返却先とActorを固定する。
    /// </summary>
    /// <param name="trigger">貸すActor</param>
    /// <param name="release">返却先</param>
    /// <param name="active">有効な貸し出し一覧</param>
    internal CombatColliderLease(PhysicsTrigger trigger, Action release, HashSet<CombatColliderLease> active) {

        _trigger = trigger;
        _release = release;
        _active = active;

    }

}
