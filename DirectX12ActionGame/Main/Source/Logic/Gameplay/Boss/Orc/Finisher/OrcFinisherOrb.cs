using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 背後で妖精の群れを球状に集め、同じ群れを胸へ発射して返却する。
/// </summary>
internal sealed class OrcFinisherOrb : IDisposable {

    /// <summary>
    /// 球の位置と設定の正本を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 開始属性の球の各層の生成元を保持する。
    /// </summary>
    private readonly IReadOnlyList<string> _effects;
    /// <summary>
    /// 球の内外へ密集する妖精の各層の表示Handleを保持する。
    /// </summary>
    private readonly List<NativeParticleEffect> _particles = [];
    /// <summary>
    /// 発射時の球の中心を保持する。
    /// </summary>
    private Vector3 _launch;
    /// <summary>
    /// 発射時に固定した胸の位置を保持する。
    /// </summary>
    private Vector3 _impact;
    /// <summary>
    /// 発射前まで連続した群れの回転時計を保持する。
    /// </summary>
    private float _chargeElapsed;

    /// <summary>
    /// 成長または飛行中の球の中心を取得する。
    /// </summary>
    internal Vector3 Position { get; private set; }
    /// <summary>
    /// 配置の正本と現在属性の表示を接続する。
    /// </summary>
    /// <param name="actors">演出の俳優</param>
    /// <param name="effects">球の各層のParticle JSON</param>
    internal OrcFinisherOrb(OrcFinisherActors actors, IReadOnlyList<string> effects) {

        _actors = actors;
        _effects = effects;
        Position = ChargePosition();

    }

    /// <summary>
    /// 命中・中断・再戦で球の全層を返す。
    /// </summary>
    public void Dispose() {

        foreach (NativeParticleEffect particle in _particles) {

            particle.Dispose();

        }
        _particles.Clear();

    }

    /// <summary>
    /// 掌から離れた背後に、既存の妖精画像だけで密集した群れを作る。
    /// </summary>
    internal void Begin() {

        Dispose();
        Position = ChargePosition();
        _chargeElapsed = 0;
        _actors.Player.Sounds?.SetLoop("finisher_charge_loop", _actors.Player, true, Position);
        foreach (string path in _effects) {

            NativeParticleEffect particle = _actors.Boss.CreateCinematicParticle(path, Position);
            _particles.Add(particle);
            particle.SetScale(float.Epsilon);

        }

    }
    /// <summary>
    /// 背後の中心を保ち、吸収に合わせて球の半径を育てる。
    /// </summary>
    /// <param name="elapsed">溜め開始からの実秒数</param>
    internal void Charge(float elapsed) {

        float t = Math.Clamp(elapsed / _actors.Settings.Orb.GrowSeconds, 0, 1);
        float size = GameMath.SmoothStep(t);
        Position = ChargePosition();
        _chargeElapsed = elapsed;
        Present(MathF.Max(0.01f, size) * _actors.Settings.Orb.Radius, elapsed);

    }
    /// <summary>
    /// 球を破棄せず、現在位置と胸を発射の両端として固定する。
    /// </summary>
    /// <param name="impact">固定した胸のWorld位置</param>
    internal void Launch(Vector3 impact) {

        _launch = Position;
        _impact = impact;

    }
    /// <summary>
    /// 構えの方向へまっすぐ加速し、胸へ達する同じ妖精の群れを動かす。
    /// </summary>
    /// <param name="elapsed">発射からの実秒数</param>
    internal void Fly(float elapsed) {

        float t = Math.Clamp(elapsed / _actors.Settings.Timing.Flight, 0, 1);
        Position = Vector3.Lerp(_launch, _impact, t * t);
        Present(_actors.Settings.Orb.Radius, _chargeElapsed + elapsed);

    }

    /// <summary>
    /// 手の骨へ追従せず、プレイヤーの背後の独立した中心を求める。
    /// </summary>
    /// <returns>球のWorld位置</returns>
    private Vector3 ChargePosition() => _actors.Airborne - _actors.Player.Forward * _actors.Settings.Orb.BackDistance + Vector3.UnitY * _actors.Settings.Orb.Height;
    /// <summary>
    /// 各層の妖精へ同じ中心と半径を反映し、群れの内外の流れを重ねる。
    /// </summary>
    /// <param name="radius">現在の表示半径</param>
    /// <param name="elapsed">溜めから連続した実秒数</param>
    private void Present(float radius, float elapsed) {

        _actors.Player.Sounds?.SetLoop("finisher_charge_loop", _actors.Player, true, Position);

        for (int index = 0; index < _particles.Count; ++index) {

            NativeParticleEffect particle = _particles[index];
            float direction = index % 2 == 0 ? 1 : -1;
            Vector3 rotation = new(index * 35 + elapsed * 20, index * 55 + elapsed * 30 * direction, index * 20 + elapsed * 10);

            particle.SetPosition(Position.X, Position.Y, Position.Z);
            particle.SetScale(radius);
            particle.SetRotation(rotation);

        }

    }

}
