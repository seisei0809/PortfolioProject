using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強化の段階が有効な間だけボスのオーラを出し、ボスへ追従させる。
/// 出すかどうかは状態のオーラの扱いと強化の設定から決め、表示の寿命はここで管理する。
/// </summary>
internal sealed class BossAuraPresenter {

    /// <summary>
    /// オーラを出すEffekseerの窓口を保持する。
    /// </summary>
    private readonly BossEffects _effects;
    /// <summary>
    /// 現在再生しているオーラのEffectを保持する。出ていなければnull。
    /// </summary>
    private EffekseerInstance? _aura;

    /// <summary>
    /// Effekseerの窓口を受け取る。
    /// </summary>
    /// <param name="effects">オーラを出すEffekseerの窓口</param>
    internal BossAuraPresenter(BossEffects effects) {

        _effects = effects;

    }
    /// <summary>
    /// 状態のオーラの扱いと強化の設定に合わせて、オーラを出す・出し直す・止める。
    /// 寿命や上限で解放された場合は、次のFrameで出し直す。
    /// </summary>
    /// <param name="alive">ボスが生きているか</param>
    /// <param name="mode">現在の状態のオーラの扱い</param>
    /// <param name="empower">現在の段階の強化の設定。無ければnull</param>
    /// <param name="position">ボスの位置</param>
    internal void Refresh(bool alive, BossAuraMode mode, BossPhaseEmpowerSettings? empower, Vector3 position) {

        // せめぎあい中は前の段階のオーラを保ち、成功で段階が進んでも次の気を先に出さない。
        if (mode == BossAuraMode.Hold) {

            return;

        }

        if (!alive || mode != BossAuraMode.Follow || empower is null) {

            Stop();
            return;

        }

        if (_aura is null) {

            _aura = _effects.Spawn(empower.Aura, position, scale: empower.AuraScale, attach: true);
            return;

        }

        if (!_effects.IsActive(_aura)) {

            _aura = null;

        }

    }
    /// <summary>
    /// オーラのEffectを止める。
    /// </summary>
    internal void Stop() {

        _effects.Stop(_aura);
        _aura = null;

    }
    /// <summary>
    /// 再戦の初期化で、Effectが既に全て止められた後に参照を捨てる。
    /// </summary>
    internal void Forget() => _aura = null;

}
