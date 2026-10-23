using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 到着から払い終了まで、固定した箱で最初の相手へ一度だけ接触を通知する。
/// </summary>
internal sealed class HeavyBoxContact : IDisposable {

    /// <summary>
    /// 攻撃元を保持する。
    /// </summary>
    private readonly Character _owner;
    /// <summary>
    /// 発射時に固定した中心を保持する。
    /// </summary>
    private readonly Vector3 _center;
    /// <summary>
    /// 設定と溜め倍率を反映した寸法を保持する。
    /// </summary>
    private readonly Vector3 _size;
    /// <summary>
    /// 発射時の向きを保持する。
    /// </summary>
    private readonly float _yaw;
    /// <summary>
    /// 最初の接触の通知先を保持する。
    /// </summary>
    private readonly Action<Character> _onHit;
    /// <summary>
    /// 発射時のPool世代を保持する。
    /// </summary>
    private readonly int _generation;
    /// <summary>
    /// 借りた実体を保持する。
    /// </summary>
    private CombatColliderLease? _collider;
    /// <summary>
    /// 接触または取消を済ませたかを保持する。
    /// </summary>
    private bool _finished;

    /// <summary>
    /// 発射時の箱と通知先を固定する。Actorは到着時に借りる。
    /// </summary>
    /// <param name="owner">攻撃元</param>
    /// <param name="center">箱の中心</param>
    /// <param name="size">全寸法</param>
    /// <param name="yaw">Y回転（度）</param>
    /// <param name="onHit">最初の接触の通知先</param>
    internal HeavyBoxContact(Character owner, Vector3 center, Vector3 size, float yaw, Action<Character> onHit) {

        _owner = owner;
        _center = center;
        _size = size;
        _yaw = yaw;
        _onHit = onHit;
        _generation = owner.CombatColliders.Generation;

    }

    /// <summary>
    /// 終了・取消で箱を返し、再度の到着も拒否する。
    /// </summary>
    public void Dispose() {

        _finished = true;
        _collider?.Dispose();

    }

    /// <summary>
    /// 到着時に箱を有効化する。取消・再戦前の遅延到着は処理しない。
    /// </summary>
    internal void Begin() {

        if (_finished || _collider is not null || !_owner.IsCombatActive || _generation != _owner.CombatColliders.Generation) {

            return;

        }
        _collider = _owner.CombatColliders.Rent(PhysicsShape.Box);
        _collider.Trigger.Place(_center, _size, _yaw);
        _collider.Trigger.SetEnabled(true);
        Tick();

    }
    /// <summary>
    /// 同陣営と無効な相手を除き、最初に箱へ触れた相手を通知する。
    /// </summary>
    internal void Tick() {

        if (_finished || _collider is not { IsActive: true }) {

            return;

        }
        Character? touched = CombatRegistry.For(_owner.Scene).Characters.FirstOrDefault(candidate =>
            candidate.Team != _owner.Team && candidate.Overlaps(_collider.Trigger));
        if (touched is not null) {

            _finished = true;
            _onHit(touched);

        }

    }

}
