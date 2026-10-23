using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// アッパーの間、通常の周回妖精も小さい光へそろえ、拳と上体を大きな光で隠さないようにする。
/// 終了・中断では各個体の元の表示へ戻す。
/// </summary>
internal sealed class PhaseBreakFairyPresentation : IDisposable {

    /// <summary>
    /// 演出の開始前に各個体が使っていた表示を保持する。
    /// </summary>
    private readonly List<Original> _originals = [];

    /// <summary>
    /// Playerが所有する周回妖精の表示を、現在属性のアッパー用の光へ切り替える。
    /// </summary>
    /// <param name="player">妖精を所有するPlayer</param>
    /// <param name="effect">現在属性の小さい妖精のParticle JSON</param>
    internal void Begin(PlayerController player, string effect) {

        Dispose();
        foreach (FairyCompanion fairy in player.Scene.GetComponents<FairyCompanion>().Where(f => f.Owner == player.GameObject)) {

            if (fairy.GameObject.GetComponent<ParticleEmitter>() is ParticleEmitter emitter) {

                _originals.Add(new Original(emitter, emitter.EffectPath));
                emitter.SetEffect(effect);

            }

        }

    }
    /// <summary>
    /// 元の表示を戻し、保存した参照を解放する。
    /// </summary>
    public void Dispose() {

        foreach (Original original in _originals) {

            original.Emitter.SetEffect(original.Effect);

        }
        _originals.Clear();

    }
    /// <summary>
    /// 一個体のEmitterと、演出前のParticle JSONをまとめる。
    /// </summary>
    /// <param name="Emitter">表示を切り替えるEmitter</param>
    /// <param name="Effect">元のParticle JSON</param>
    private sealed record Original(ParticleEmitter Emitter, string Effect);

}
