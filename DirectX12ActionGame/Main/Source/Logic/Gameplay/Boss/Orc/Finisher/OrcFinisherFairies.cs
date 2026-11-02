using System.Numerics;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じ妖精の現在位置から背後の収束点へ集め、背後の収束点から胸への曲線飛行を担当する。
/// </summary>
internal sealed class OrcFinisherFairies : IDisposable {

    /// <summary>
    /// 演出の俳優を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 取得した飛行の制御権と元の表示を保持する。
    /// </summary>
    private readonly List<Flight> _flights = [];
    /// <summary>
    /// 演出開始時の属性の放出・命中表示を保持する。
    /// </summary>
    private readonly OrcFinishParticleSettings _palette;
    /// <summary>
    /// 既存個体とは独立した大量の光の飛行を保持する。
    /// </summary>
    private readonly OrcFinisherBarrage _barrage;
    /// <summary>
    /// 画面外周から背後の収束点へ流れ込む光の所有権を保持する。
    /// </summary>
    private readonly OrcFinisherAbsorption _absorption;
    /// <summary>
    /// 自分が発生させた一回限りのネイティブ側の粒子を保持する。
    /// </summary>
    private readonly List<NativeParticleEffect> _impacts = [];
    /// <summary>
    /// 背後に育て、同じ表示のまま発射する球の所有権を保持する。
    /// </summary>
    private readonly OrcFinisherOrb _orb;
    /// <summary>
    /// 発射時の背後の収束点のWorld位置を保持する。
    /// </summary>
    private Vector3 _launch;
    /// <summary>
    /// 発射時の胸のWorld位置を保持する。
    /// </summary>
    private Vector3 _impact;

    /// <summary>
    /// 背後の収束点の周回時計を段階間で連続させる。
    /// </summary>
    internal float GatherElapsed { get; private set; }
    /// <summary>
    /// 背後で育てる球の現在の中心を取得する。
    /// </summary>
    internal Vector3 ChargeCenter => _orb.Position;
    /// <summary>
    /// 大量の光の先頭を追うカメラの注視位置を取得する。
    /// </summary>
    internal Vector3 FlightFocus { get; private set; }
    /// <summary>
    /// 既存の妖精を選択する。制御は収束を始める時に取得する。
    /// </summary>
    /// <param name="actors">演出の俳優</param>
    /// <param name="palette">現在属性の表示設定（存在は演出の開始時に確認済み）</param>
    internal OrcFinisherFairies(OrcFinisherActors actors, OrcFinishParticleSettings palette) {

        _actors = actors;
        _palette = palette;
        _barrage = new OrcFinisherBarrage(actors, _palette.Barrage);
        _absorption = new OrcFinisherAbsorption(actors, _palette.Absorption);
        _orb = new OrcFinisherOrb(actors, _palette.Charge);

    }

    /// <summary>
    /// 終了・中断で表示と飛行の所有権を一度だけ返す。
    /// </summary>
    public void Dispose() {

        StopCharge();
        ReturnFlights();
        foreach (NativeParticleEffect particle in _impacts) {

            particle.Dispose();

        }
        _impacts.Clear();

    }

    /// <summary>
    /// 現在位置を保存し、背後の収束点へ集める全個体を開始時の属性色へ統一する。
    /// </summary>
    internal void BeginGather() {

        _orb.Begin();

        foreach (FairyCompanion fairy in _actors.Boss.Scene.GetComponents<FairyCompanion>().Where(f => f.Owner == _actors.Player.GameObject).OrderBy(f => f.Slot)) {

            ParticleEmitter? emitter = fairy.GameObject.GetComponent<ParticleEmitter>();
            Flight flight = new(fairy.AcquireCinematicFlight(), fairy.Position, emitter, emitter?.EffectPath);
            _flights.Add(flight);
            emitter?.SetEffect(_palette.Gather);

        }

    }
    /// <summary>
    /// 既存個体を背後の収束点へ集めて保持し、外周からの吸収だけを流し続ける。
    /// </summary>
    /// <param name="elapsed">収束開始からの実時間</param>
    internal void Gather(float elapsed) {

        GatherElapsed = elapsed;
        _orb.Charge(elapsed);
        Vector3 center = _orb.Position;
        FlightFocus = center;
        _absorption.Update(elapsed, center);
        float k = Math.Clamp(elapsed / _actors.Settings.Timing.Gather, 0, 1);
        float eased = GameMath.SmoothStep(k);
        for (int index = 0; index < _flights.Count; ++index) {

            Flight flight = _flights[index];
            // 到着後に上下へ往復させず、球状の妖精の群れの中へ留める。
            Vector3 to = center + _actors.Side * (0.05f * (index - (_flights.Count - 1) * 0.5f));
            Vector3 control = (flight.Start + center) * 0.5f;
            flight.Control.MoveTo(ProjectileFlight.Quadratic(flight.Start, control, to, eased));

        }

    }
    /// <summary>
    /// 背後の収束点を離れる瞬間の座標を固定する。胸へ到着するまで命中演出は出さない。
    /// </summary>
    internal void Launch() {

        StopCharge();
        _launch = _orb.Position;
        _impact = _actors.Boss.AimPoint;
        _orb.Launch(_impact);
        _barrage.Launch(_launch, _impact);
        FlightFocus = _launch;
        foreach (Flight flight in _flights) {

            flight.Launch = flight.Control.Position;
            flight.Emitter?.SetEffect(_palette.Flight);

        }

    }
    /// <summary>
    /// 空中の背後の収束点から胸へ、個体が判別できる幅で斜めに飛ばす。
    /// </summary>
    /// <param name="elapsed">発射からの実時間</param>
    internal void Fly(float elapsed) {

        _barrage.Fly(elapsed);
        _orb.Fly(elapsed);

        float k = Math.Clamp(elapsed / _actors.Settings.Timing.Flight, 0, 1);
        FlightFocus = _orb.Position;
        for (int index = 0; index < _flights.Count; ++index) {

            _flights[index].Control.MoveTo(Vector3.Lerp(_flights[index].Launch, _impact, k * k));

        }

    }
    /// <summary>
    /// 元の表示を返し、現在位置から通常の追従へ戻す。
    /// </summary>
    internal void ReturnFlights() {

        _barrage.Dispose();
        _orb.Dispose();

        foreach (Flight flight in _flights) {

            if (flight.OriginalEffect is not null) {

                flight.Emitter?.SetEffect(flight.OriginalEffect);

            }
            flight.Control.Dispose();

        }
        _flights.Clear();

    }
    /// <summary>
    /// 胸への到着時に、現在属性のネイティブ側の粒子だけを重ねる。
    /// </summary>
    internal void Impact() {

        _actors.Player.Sounds?.SetLoop("finisher_charge_loop", _actors.Player, false);
        _actors.Player.Sounds?.Play("finisher_hit", _actors.Boss.AimPoint);
        _actors.Boss.Sounds?.Play("damage", _actors.Boss.AimPoint);

        foreach (string path in _palette.Impact) {

            NativeParticleEffect particle = _actors.Boss.CreateCinematicParticle(path, _actors.Boss.AimPoint);
            _impacts.Add(particle);
            particle.SetScale(_actors.Settings.ImpactScale);

        }

    }
    /// <summary>
    /// 自然消滅を終えたParticleを解放する。
    /// </summary>
    internal void Tick() {

        for (int i = _impacts.Count - 1; i >= 0; --i) {

            if (!_impacts[i].IsPlaying) {

                _impacts[i].Dispose();
                _impacts.RemoveAt(i);

            }

        }

    }

    /// <summary>
    /// 発射・中断時に背後の収束点のチャージだけを停止して解放する。
    /// </summary>
    private void StopCharge() {

        _absorption.Dispose();

    }
    /// <summary>
    /// 一個体の制御権と復元する表示を保持する。
    /// </summary>
    /// <param name="Control">所有する飛行</param>
    /// <param name="Start">取得時の位置</param>
    /// <param name="Emitter">同じ個体の描画担当</param>
    /// <param name="OriginalEffect">元のEffect</param>
    private sealed record Flight(FairyCinematicFlight Control, Vector3 Start, ParticleEmitter? Emitter, string? OriginalEffect) {

        /// <summary>
        /// 背後の収束点を離れた瞬間の個体の位置を取得または設定する。
        /// </summary>
        internal Vector3 Launch { get; set; }

    }

}
