using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 決めの一撃の間、Playerの右拳に現在の属性の光をまとわせる。拳の位置へ毎Frame動かし、命中の後の設定の秒数で止める。
/// </summary>
internal sealed class PhaseBreakFistGlow {

    /// <summary>
    /// 光の発生と移動を担当するEffectSpawnerを保持する。シーンに無い時はnull。
    /// </summary>
    private EffectSpawner? _spawner;
    /// <summary>
    /// 右拳にまとわせている光のParticle Effectを保持する。出していない時はnull。
    /// </summary>
    private NativeParticleEffect? _effect;
    /// <summary>
    /// 命中の後に光を止めるまでの残り秒数を保持する。命中までは無限大で止めない。
    /// </summary>
    private float _remaining = float.PositiveInfinity;

    /// <summary>
    /// 右拳の位置に、指定の属性の光を出す。前の光があれば止めてから出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="glow">出す光のEffectと大きさ</param>
    internal void Begin(OrcBossController owner, OrcPhaseBreakEffectSettings glow) {

        Stop();
        _spawner = owner.Scene.GetComponents<EffectSpawner>().FirstOrDefault();
        _remaining = float.PositiveInfinity;
        _effect = _spawner?.Spawn(glow.Effect, PhaseBreakPoints.RightHand(owner), scale: glow.Scale, owner: owner.Player);

    }
    /// <summary>
    /// 右拳の位置へ光を追従させ、命中の後の残り秒数が尽きたら止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void Tick(OrcBossController owner, float deltaSeconds) {

        if (_effect is null) {

            return;

        }

        if (!_effect.IsPlaying) {

            _effect = null;
            return;

        }

        _spawner?.Move(_effect, PhaseBreakPoints.RightHand(owner));
        if (float.IsFinite(_remaining)) {

            _remaining -= deltaSeconds;
            if (_remaining <= 0.0f) {

                Stop();

            }

        }

    }
    /// <summary>
    /// 命中の後、指定の秒数だけ光を残してから止めるように設定する。
    /// </summary>
    /// <param name="seconds">命中から止めるまでの秒数</param>
    internal void EndAfter(float seconds) => _remaining = seconds;
    /// <summary>
    /// 光を止める。出していなければ何もしない。
    /// </summary>
    internal void Stop() {

        _effect?.Stop();
        _effect = null;

    }

}
