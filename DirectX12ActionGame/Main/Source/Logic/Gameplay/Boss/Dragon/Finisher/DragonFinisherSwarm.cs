using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 広がった発射位置から妖精を1体ずつ飛ばす。飛行と火花を所有し、終了時に解放する。
/// </summary>
internal sealed class DragonFinisherSwarm : IDisposable {

    /// <summary>
    /// 発射と軌道の設定を保持する。
    /// </summary>
    private readonly DragonFinisherSwarmSettings _settings;
    /// <summary>
    /// 最初に発射する台本時刻を保持する。
    /// </summary>
    private readonly float _release;
    /// <summary>
    /// 飛行または火花を再生中の妖精を保持する。
    /// </summary>
    private readonly List<DragonFinisherFairy> _fairies = [];
    /// <summary>
    /// すでに発射した数を保持する。
    /// </summary>
    private int _launched;
    /// <summary>
    /// 実際に命中した数を保持する。
    /// </summary>
    private int _arrived;
    /// <summary>
    /// 直前の台本時刻を保持する。
    /// </summary>
    private float _previousTime;

    /// <summary>
    /// 先頭の妖精が命中する台本時刻を取得する。
    /// </summary>
    internal float FirstImpact => _release + _settings.FlightSeconds;
    /// <summary>
    /// 最初の妖精の発射時刻を取得する。
    /// </summary>
    internal float ReleaseTime => _release;
    /// <summary>
    /// 現在の命中による揺れの振幅を取得する。
    /// </summary>
    internal float HitShake { get; private set; }

    /// <summary>
    /// 設定と発射開始時刻を受け取る。
    /// </summary>
    /// <param name="settings">妖精の設定</param>
    /// <param name="release">最初の発射時刻</param>
    internal DragonFinisherSwarm(DragonFinisherSwarmSettings settings, float release) {

        _settings = settings;
        _release = release;

    }
    /// <summary>
    /// 再生中の妖精と火花を解放し、再戦に備えて発射数を戻す。
    /// </summary>
    public void Dispose() {

        foreach (DragonFinisherFairy fairy in _fairies) {

            fairy.Particle.Dispose();

        }

        _fairies.Clear();
        _launched = 0;
        _arrived = 0;
        _previousTime = 0.0f;
        HitShake = 0.0f;

    }

    /// <summary>
    /// 台本時刻に追いつくまで発射し、各妖精の曲線飛行と命中を進める。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="time">台本時刻</param>
    internal void Tick(BossController owner, float time) {

        HitShake *= MathF.Exp(-Math.Max(0.0f, time - _previousTime) / _settings.HitSeconds);
        _previousTime = time;
        if (time >= FirstImpact + (_settings.Count - 1) * _settings.Interval + _settings.HitSeconds) {

            HitShake = 0.0f;

        }
        while (_launched < _settings.Count && time >= _release + _launched * _settings.Interval) {

            Launch(owner, _launched++);

        }

        for (int index = _fairies.Count - 1; index >= 0; --index) {

            DragonFinisherFairy fairy = _fairies[index];
            float elapsed = time - fairy.StartTime;
            if (elapsed >= _settings.FlightSeconds + _settings.HitSeconds) {

                fairy.Particle.Dispose();
                _fairies.RemoveAt(index);
                continue;

            }

            if (fairy.Arrived) {

                continue;

            }

            Vector3 target = owner.AimPoint + fairy.TargetOffset;
            float progress = Math.Clamp(elapsed / _settings.FlightSeconds, 0.0f, 1.0f);
            Vector3 position = ProjectileFlight.Quadratic(fairy.From, fairy.Control, target, progress * progress);
            fairy.Particle.SetPosition(position.X, position.Y, position.Z);
            if (progress >= 1.0f) {

                fairy.Particle.Dispose();
                fairy.Particle = owner.CreateCinematicParticle(ElementPath(owner, _settings.HitEffect), target);
                float pressure = _settings.Count > 1 ? (float)_arrived / (_settings.Count - 1) : 1.0f;
                fairy.Particle.SetScale(float.Lerp(_settings.HitScale[0], _settings.HitScale[1], pressure));
                HitShake = float.Lerp(_settings.HitShake[0], _settings.HitShake[1], pressure);
                ++_arrived;
                fairy.Arrived = true;

            }

        }

    }
    /// <summary>
    /// 背後の楕円内から妖精を出し、相手へ収束する曲線を決める。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="index">発射番号</param>
    private void Launch(BossController owner, int index) {

        Vector3 forward = owner.Player.Forward;
        Vector3 right = GameMath.RightOf(forward);
        float angle = index * _settings.AngleStep;
        float radius = MathF.Sqrt((index + 0.5f) / _settings.Count);
        float side = MathF.Cos(angle);
        float up = MathF.Sin(angle);
        float[] spread = _settings.SourceRadius;
        Vector3 start = DragonCinematicStage.Local(owner.Player.Position, forward, _settings.SourceOffset)
            + right * (side * radius * spread[0]) + Vector3.UnitY * (up * radius * spread[1])
            + forward * (up * spread[2]);
        Vector3 control = Vector3.Lerp(start, owner.AimPoint, 0.5f)
            + right * (side * _settings.ArcSide) + Vector3.UnitY * _settings.ArcUp;
        NativeParticleEffect particle = owner.CreateCinematicParticle(ElementPath(owner, _settings.Effect), start);
        particle.SetScale(_settings.Scale);
        _fairies.Add(new DragonFinisherFairy {
            Particle = particle, StartTime = _release + index * _settings.Interval, From = start, Control = control,
            TargetOffset = (right * side + Vector3.UnitY * up) * (radius * _settings.TargetRadius)
        });

    }
    /// <summary>
    /// ParticleのPathを選択中の属性の名前で解決する。
    /// </summary>
    /// <param name="owner">プレイヤーの属性を持つボス</param>
    /// <param name="path">属性の置換部分を含むPath</param>
    /// <returns>今回の属性だけを描くPath</returns>
    private static string ElementPath(BossController owner, string path) => path.Replace("{Element}",
        DragonCinematicPlayer.ElementName(owner.Player.Element), StringComparison.Ordinal);

}
