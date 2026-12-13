using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の時刻にエフェクト（Effekseerと粒子）を出し、付いて動く物を基準へ動かし、止める時刻や終了時に止める。
/// </summary>
internal sealed class CinematicEffectTrack : CinematicTrack {

    /// <summary>
    /// 演出の座標系と基準の求め方を保持する。
    /// </summary>
    private readonly BossCinematicStage _stage;
    /// <summary>
    /// エフェクトの合図の並びを保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicEffectCue> _cues;
    /// <summary>
    /// 出しているエフェクトのうち、付いて動くか止める時刻がある物を保持する。
    /// </summary>
    private readonly List<ActiveCue> _active = [];

    /// <summary>
    /// 座標系と合図の並びを受け取る。
    /// </summary>
    /// <param name="stage">演出の座標系</param>
    /// <param name="cues">エフェクトの合図の並び</param>
    internal CinematicEffectTrack(BossCinematicStage stage, IReadOnlyList<CinematicEffectCue> cues) {

        _stage = stage;
        _cues = cues;

    }
    /// <summary>
    /// 区間に入った合図のエフェクトを出し、出している物を更新する。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        foreach (CinematicEffectCue cue in _cues) {

            if (cue.Time > from && cue.Time <= to) {

                Spawn(cue);

            }

        }

        for (int index = _active.Count - 1; index >= 0; --index) {

            ActiveCue active = _active[index];
            if (active.Cue.Stop > 0.0f && to >= active.Cue.Stop) {

                Stop(active);
                _active.RemoveAt(index);
                continue;

            }

            if (active.Cue.Follow) {

                (Vector3 position, Vector3 forward) = Place(active.Cue);
                active.Particle?.SetPosition(position.X, position.Y, position.Z);
                _stage.Boss.Effects.Move(active.Instance, position, new Vector3(0.0f, GameMath.YawDegreesOf(forward), 0.0f) + active.RotationOffset);

            }

        }

    }
    /// <summary>
    /// 出しているエフェクトをすべて止める。
    /// </summary>
    internal override void Stop() {

        foreach (ActiveCue active in _active) {

            Stop(active);

        }

        _active.Clear();

    }

    /// <summary>
    /// 合図のエフェクトを層の数だけ出す。粒子は必ず止めるので保持し、Effekseerは付いて動くか止める時刻がある時だけ保持する。
    /// </summary>
    /// <param name="cue">エフェクトの合図</param>
    private void Spawn(CinematicEffectCue cue) {

        string path = cue.Effect.Replace("{Element}", BossCinematicPlayer.ElementName(_stage.Player.Element), StringComparison.Ordinal);
        (Vector3 position, Vector3 forward) = Place(cue);
        Vector3 rotation = new(0.0f, GameMath.YawDegreesOf(forward), 0.0f);
        IReadOnlyList<float> layers = cue.Layers.Count > 0 ? cue.Layers : [1.0f];
        Vector3 rotationStep = new(cue.LayerRotationStep[0], cue.LayerRotationStep[1], cue.LayerRotationStep[2]);
        for (int index = 0; index < layers.Count; ++index) {

            float scale = cue.Scale * layers[index];
            Vector3 layerRotation = rotationStep * index;
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {

                NativeParticleEffect particle = _stage.Boss.CreateCinematicParticle(path, position, cue.TimeGroup ?? TimeGroups.Default);
                particle.SetScale(scale);
                particle.SetRotation(rotation + layerRotation);
                _active.Add(new ActiveCue(cue, particle, null, layerRotation));
                continue;

            }

            EffekseerInstance? instance = _stage.Boss.Effects.Spawn(path, position, rotation + layerRotation, scale, timeGroup: cue.TimeGroup);
            if (instance is not null && (cue.Follow || cue.Stop > 0.0f)) {

                _active.Add(new ActiveCue(cue, null, instance, layerRotation));

            }

        }

    }
    /// <summary>
    /// 合図の基準とずれから、エフェクトを置く位置と水平の正面を求める。
    /// </summary>
    /// <param name="cue">エフェクトの合図</param>
    /// <returns>位置と水平の正面</returns>
    private (Vector3 Position, Vector3 Forward) Place(CinematicEffectCue cue) => _stage.Place(cue.Anchor, cue.Bone, cue.Offset);
    /// <summary>
    /// エフェクトを止める。
    /// </summary>
    /// <param name="active">止めるエフェクト</param>
    private void Stop(ActiveCue active) {

        active.Particle?.Dispose();
        _stage.Boss.Effects.Stop(active.Instance);

    }

    /// <summary>
    /// 出しているエフェクト1つ。
    /// </summary>
    /// <param name="Cue">エフェクトの合図</param>
    /// <param name="Particle">粒子の時の再生</param>
    /// <param name="Instance">Effekseerの時の再生</param>
    /// <param name="RotationOffset">各層に加える回転</param>
    private sealed record ActiveCue(CinematicEffectCue Cue, NativeParticleEffect? Particle, EffekseerInstance? Instance, Vector3 RotationOffset);

}
