namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Hit Stopと溜め（holdの時間窓）の間だけボスのアニメーションを止める。
/// 止めている状態が変わった時だけAnimatorへ伝える。
/// </summary>
internal sealed class BossAnimationPause {

    /// <summary>
    /// 止めるAnimationの再生部品を保持する。
    /// </summary>
    private readonly PlayerAnimator _animator;
    /// <summary>
    /// Hit Stopで止めているかを保持する。
    /// </summary>
    private bool _hitStopped;
    /// <summary>
    /// Animationを実際に止めている状態を保持する。
    /// </summary>
    private bool _paused;

    /// <summary>
    /// 止める対象のAnimatorを受け取る。
    /// </summary>
    /// <param name="animator">Animationの再生部品</param>
    internal BossAnimationPause(PlayerAnimator animator) {

        _animator = animator;

    }
    /// <summary>
    /// Hit Stopの開始と終了に合わせて、Animationを止める、または再開する。
    /// 終了時に溜めの窓が続いている間は止めたままにし、続きはRefreshで決める。
    /// </summary>
    /// <param name="stopped">Hit Stopで止めるか</param>
    /// <param name="holding">溜めの時間窓が続いているか</param>
    internal void SetHitStop(bool stopped, bool holding) {

        _hitStopped = stopped;
        if (stopped != _paused && (stopped || !holding)) {

            Apply(stopped);

        }

    }
    /// <summary>
    /// Hit Stopと溜めの組み合わせを見て、止めている状態が変わった時だけ切り替える。
    /// </summary>
    /// <param name="holdingWhileAlive">溜めの時間窓が続いていて、ボスが生きているか</param>
    internal void Refresh(bool holdingWhileAlive) {

        bool paused = _hitStopped || holdingWhileAlive;
        if (paused != _paused) {

            Apply(paused);

        }

    }
    /// <summary>
    /// 再戦の初期化で、Hit Stopの記録と止めている状態を戻す。
    /// </summary>
    internal void Reset() {

        _hitStopped = false;
        if (_paused) {

            Apply(false);

        }

    }

    /// <summary>
    /// Animatorへ止める・再開を伝え、記録を更新する。
    /// </summary>
    /// <param name="paused">止めるならtrue</param>
    private void Apply(bool paused) {

        _paused = paused;
        _animator.SetPaused(paused);

    }

}
