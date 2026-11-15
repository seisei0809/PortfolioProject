using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常の妖精を一時的に背後へ集め、放出後に相手へ送り、終了時に元の周回へ返す。
/// </summary>
internal sealed class DragonFinisherCompanions : IDisposable {

    /// <summary>
    /// 借りた個体と復元先を保持する。
    /// </summary>
    private readonly List<DragonFinisherCompanion> _flights = [];
    /// <summary>
    /// 群れと共通の発射位置と時間を保持する。
    /// </summary>
    private readonly DragonFinisherSwarmSettings _settings;
    /// <summary>
    /// 台本内の発射時刻を保持する。
    /// </summary>
    private readonly float _release;

    /// <summary>
    /// 同じプレイヤーに属する妖精の飛行を取得する。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="settings">群れの発射の設定</param>
    /// <param name="release">発射時刻</param>
    internal DragonFinisherCompanions(BossController owner, DragonFinisherSwarmSettings settings, float release) {

        _settings = settings;
        _release = release;
        foreach (FairyCompanion fairy in owner.Scene.GetComponents<FairyCompanion>().Where(fairy => fairy.Owner == owner.Player.GameObject)) {

            ParticleEmitter? emitter = fairy.GameObject.GetComponent<ParticleEmitter>();
            _flights.Add(new DragonFinisherCompanion(fairy.AcquireCinematicFlight(), fairy.Position, emitter, emitter?.EffectPath));
            emitter?.SetEffect(settings.Effect.Replace("{Element}", DragonCinematicPlayer.ElementName(owner.Player.Element), StringComparison.Ordinal));

        }

    }

    /// <summary>
    /// 元のParticleへ戻し、飛行の所有権を一度だけ返す。
    /// </summary>
    public void Dispose() {

        foreach (DragonFinisherCompanion flight in _flights) {

            if (flight.OriginalEffect is { } effect) {

                flight.Emitter?.SetEffect(effect);

            }
            flight.Control.Dispose();

        }
        _flights.Clear();

    }

    /// <summary>
    /// Nativeの姿勢更新後に、同じ集合点から発射先まで既存の妖精を同期する。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="time">台本の時刻</param>
    internal void Sync(BossController owner, float time) {

        if (time >= _release + _settings.FlightSeconds) {

            Dispose();
            return;

        }
        Vector3 center = DragonCinematicStage.Local(owner.Player.Position, owner.Player.Forward, _settings.SourceOffset);
        float gather = GameMath.SmoothStep(Math.Clamp(time / _settings.FlightSeconds, 0.0f, 1.0f));
        float flightProgress = Math.Clamp((time - _release) / _settings.FlightSeconds, 0.0f, 1.0f);
        for (int index = 0; index < _flights.Count; ++index) {

            DragonFinisherCompanion flight = _flights[index];
            Vector3 gathered = center + GameMath.RightOf(owner.Player.Forward) * ((index - (_flights.Count - 1) * 0.5f) * 0.08f);
            Vector3 position = time < _release ? Vector3.Lerp(flight.Start, gathered, gather)
                : Vector3.Lerp(gathered, owner.AimPoint, flightProgress * flightProgress);
            flight.Control.MoveTo(position);

        }

    }

}
