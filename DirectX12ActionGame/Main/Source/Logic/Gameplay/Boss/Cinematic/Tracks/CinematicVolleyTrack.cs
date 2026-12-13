using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の連射（volleys）を再生する。決めた間隔で一発ずつ光を出し、発射点から目標の今の位置へ弧を描いて飛ばし、
/// 届いたら光を消して命中のエフェクトを出す。演出が終わる時は飛んでいる光と残った命中の粒子を止める。
/// 飛ぶ光は粒子（.json、プレイヤーの妖精）とEffekseer（.efkefc、ボスの炎など）のどちらでもよい。
/// </summary>
internal sealed class CinematicVolleyTrack : CinematicTrack {

    /// <summary>
    /// 命中の粒子を残しておく秒数（自然に消えるまでの長さより長く取る）。
    /// </summary>
    private const float ImpactParticleSeconds = 1.5f;

    /// <summary>
    /// 演出の座標系と基準の求め方を保持する。
    /// </summary>
    private readonly BossCinematicStage _stage;
    /// <summary>
    /// 連射の合図の並びを保持する。
    /// </summary>
    private readonly IReadOnlyList<CinematicVolleyCue> _cues;
    /// <summary>
    /// 飛んでいる光を保持する。
    /// </summary>
    private readonly List<Bolt> _bolts = [];
    /// <summary>
    /// 命中で出した粒子と、止める時刻を保持する。
    /// </summary>
    private readonly List<(NativeParticleEffect Particle, float StopAt)> _impacts = [];

    /// <summary>
    /// 座標系と合図の並びを受け取る。
    /// </summary>
    /// <param name="stage">演出の座標系</param>
    /// <param name="cues">連射の合図の並び</param>
    internal CinematicVolleyTrack(BossCinematicStage stage, IReadOnlyList<CinematicVolleyCue> cues) {

        _stage = stage;
        _cues = cues;

    }
    /// <summary>
    /// 区間に入った発射を行い、飛んでいる光を進め、届いた光を命中させる。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    internal override void Advance(float from, float to) {

        // 合図ごとに、この区間に発射時刻が入った一発を出す。
        foreach (CinematicVolleyCue cue in _cues) {

            for (int index = 0; index < cue.Count; ++index) {

                float launchAt = cue.Time + cue.Interval * index;
                if (launchAt > from && launchAt <= to) {

                    Launch(cue, index, launchAt);

                }

            }

        }

        // 飛んでいる光を、発射点から目標の今の位置への弧の上で進める。
        for (int index = _bolts.Count - 1; index >= 0; --index) {

            Bolt bolt = _bolts[index];
            float t = Math.Clamp((to - bolt.LaunchAt) / bolt.Cue.TravelSeconds, 0.0f, 1.0f);
            Vector3 end = _stage.Place(bolt.Cue.ToAnchor, bolt.Cue.ToBone, bolt.Cue.ToOffset).Position;
            Vector3 middle = (bolt.Start + end) * 0.5f + bolt.Bulge;
            float u = 1.0f - t;
            Vector3 point = bolt.Start * (u * u) + middle * (2.0f * u * t) + end * (t * t);
            // 弧の接線（進む向き）。槍などの向きのある光をこの向きへ向ける
            Vector3 heading = (middle - bolt.Start) * (2.0f * u) + (end - middle) * (2.0f * t);
            bolt.Move(point, heading);
            if (t >= 1.0f) {

                bolt.Remove();
                _bolts.RemoveAt(index);
                Impact(bolt.Cue, end, to);

            }

        }

        // 命中の粒子は自然に消える長さを過ぎたら止める。
        for (int index = _impacts.Count - 1; index >= 0; --index) {

            if (to >= _impacts[index].StopAt) {

                _impacts[index].Particle.Dispose();
                _impacts.RemoveAt(index);

            }

        }

    }
    /// <summary>
    /// 飛んでいる光と残った命中の粒子を止める。
    /// </summary>
    internal override void Stop() {

        foreach (Bolt bolt in _bolts) {

            bolt.Remove();

        }

        _bolts.Clear();
        foreach ((NativeParticleEffect particle, float _) in _impacts) {

            particle.Dispose();

        }

        _impacts.Clear();

    }

    /// <summary>
    /// 一発の光を発射点に出し、弧の膨らむ向きを決める。
    /// </summary>
    /// <param name="cue">連射の合図</param>
    /// <param name="index">何発目か</param>
    /// <param name="launchAt">発射時刻</param>
    private void Launch(CinematicVolleyCue cue, int index, float launchAt) {

        Vector3 start = _stage.Place(cue.FromAnchor, cue.FromBone, cue.FromOffset).Position;
        Vector3 end = _stage.Place(cue.ToAnchor, cue.ToBone, cue.ToOffset).Position;
        // 飛ぶ向きに垂直な面の中で、一発ごとに黄金角だけ回した向きへ弧を膨らませ、群れが束にならず広がって飛ぶようにする。
        Vector3 direction = end - start;
        direction = direction.LengthSquared() > 0.0001f ? Vector3.Normalize(direction) : Vector3.UnitZ;
        Vector3 right = Vector3.Cross(direction, Vector3.UnitY);
        right = right.LengthSquared() > 0.0001f ? Vector3.Normalize(right) : Vector3.UnitX;
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, direction));
        float angle = index * GameMath.GoldenAngle;
        Vector3 bulge = (right * MathF.Cos(angle) + up * MathF.Sin(angle)) * cue.Curve;
        string path = Resolve(cue.Effect);
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {

            NativeParticleEffect particle = _stage.Boss.CreateCinematicParticle(path, start);
            particle.SetScale(cue.Scale);
            _bolts.Add(new Bolt(cue, (at, _) => particle.SetPosition(at.X, at.Y, at.Z), particle.Dispose, start, bulge, launchAt));
            return;

        }

        BossEffects effects = _stage.Boss.Effects;
        // Effekseerは発射の瞬間から弧の向き（始点の接線）へ向け、飛ぶ間も進む向きへ回す
        Vector3 rotation = BossProjectileFlight.Rotation((end - start) * 0.5f + bulge);
        EffekseerInstance? instance = effects.Spawn(path, start, rotation, cue.Scale);
        _bolts.Add(new Bolt(cue, (at, heading) => effects.Move(instance, at, BossProjectileFlight.Rotation(heading)), () => effects.Stop(instance), start,
            bulge, launchAt));

    }
    /// <summary>
    /// 届いた所に命中のエフェクトと音を出す。
    /// </summary>
    /// <param name="cue">連射の合図</param>
    /// <param name="position">届いた位置</param>
    /// <param name="now">今の時刻</param>
    private void Impact(CinematicVolleyCue cue, Vector3 position, float now) {

        if (cue.ImpactSound.Length > 0) {

            _stage.Boss.Sounds?.Play(cue.ImpactSound, position);

        }

        if (cue.ImpactEffect.Length == 0) {

            return;

        }

        string path = Resolve(cue.ImpactEffect);
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {

            NativeParticleEffect particle = _stage.Boss.CreateCinematicParticle(path, position);
            particle.SetScale(cue.ImpactScale);
            _impacts.Add((particle, now + ImpactParticleSeconds));
            return;

        }

        _stage.Boss.Effects.Spawn(path, position, Vector3.Zero, cue.ImpactScale);

    }
    /// <summary>
    /// Pathの{Element}をプレイヤーの今の属性へ置き換える。
    /// </summary>
    /// <param name="path">元のPath</param>
    /// <returns>属性を入れたPath</returns>
    private string Resolve(string path) => path.Replace("{Element}", BossCinematicPlayer.ElementName(_stage.Player.Element), StringComparison.Ordinal);

    /// <summary>
    /// 飛んでいる光1つ。
    /// </summary>
    /// <param name="Cue">元の合図</param>
    /// <param name="Move">光を指定の位置と進む向きへ動かす処理</param>
    /// <param name="Remove">光を消す処理</param>
    /// <param name="Start">発射点</param>
    /// <param name="Bulge">弧の膨らみ</param>
    /// <param name="LaunchAt">発射時刻</param>
    private sealed record Bolt(CinematicVolleyCue Cue, Action<Vector3, Vector3> Move, Action Remove, Vector3 Start, Vector3 Bulge, float LaunchAt);

}
