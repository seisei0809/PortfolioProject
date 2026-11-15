using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 指定時刻に着弾点を選び、隕石の飛行・予告・爆発を飛び道具の管理へ依頼する。
/// </summary>
internal sealed class DragonMeteorShower {

    /// <summary>
    /// 隕石を落とすボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 隕石の雨の設定を保持する。
    /// </summary>
    private readonly DragonMeteorSettings _settings;
    /// <summary>
    /// ステージの床と回廊の配置を保持する。
    /// </summary>
    private readonly DragonLaneSettings _lanes;
    /// <summary>
    /// 着弾点のばらつきに使う乱数を保持する。
    /// </summary>
    private readonly Random _random;
    /// <summary>
    /// 波ごとに、もう出した隕石の数を保持する。
    /// </summary>
    private readonly int[] _launched;
    /// <summary>
    /// 雨の開始からの秒数を保持する。
    /// </summary>
    private float _elapsed;

    /// <summary>
    /// 出した隕石の数の合計を取得する。
    /// </summary>
    internal int Launched { get; private set; }
    /// <summary>
    /// すべての波の隕石を出し終えたかを取得する。
    /// </summary>
    internal bool AllLaunched => Launched >= _settings.Waves.Sum(wave => wave.Count);

    /// <summary>
    /// ボス・設定・ステージの配置・乱数を受け取る。
    /// </summary>
    /// <param name="owner">隕石を落とすボス</param>
    /// <param name="settings">隕石の雨の設定</param>
    /// <param name="lanes">ステージの床と回廊の配置</param>
    /// <param name="random">着弾点のばらつきに使う乱数</param>
    internal DragonMeteorShower(BossController owner, DragonMeteorSettings settings, DragonLaneSettings lanes, Random random) {

        _owner = owner;
        _settings = settings;
        _lanes = lanes;
        _random = random;
        _launched = new int[settings.Waves.Count];

    }
    /// <summary>
    /// 雨を最初からやり直す。
    /// </summary>
    internal void Restart() {

        _elapsed = 0.0f;
        Launched = 0;
        Array.Clear(_launched);

    }
    /// <summary>
    /// 時刻を進め、出す時刻になった隕石を落とす。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    internal void Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        for (int index = 0; index < _settings.Waves.Count; ++index) {

            DragonMeteorWave wave = _settings.Waves[index];
            while (_launched[index] < wave.Count && _elapsed >= wave.Time + wave.Spacing * _launched[index]) {

                _launched[index]++;
                Launched++;
                Drop(wave);

            }

        }

    }

    /// <summary>
    /// 波の狙い方で着弾点を1つ選び、その上空から隕石を落とす。足場の無い所にしか選べなかった時は出さない。
    /// </summary>
    /// <param name="wave">落とす波</param>
    private void Drop(DragonMeteorWave wave) {

        DragonMeteorKind kind = _settings.Kinds.First(candidate => candidate.Id == wave.Kind);
        if (kind.Projectile is not { } projectile || Landing(wave) is not Vector3 landing) {

            return;

        }

        Vector3 center = new(_lanes.Center[0], landing.Y, _lanes.Center[1]);
        Vector3 outward = GameMath.FlatDirection(landing - center, 1.0e-3f, GameMath.DirectionFromYaw(_random.NextSingle() * 360.0f));
        Vector3 spawn = landing - outward * _settings.Drift + Vector3.UnitY * _settings.DropHeight;
        Vector3 velocity = (landing - spawn) / kind.FallSeconds;
        _owner.Projectiles.Launch(projectile, spawn, velocity, landing);

    }
    /// <summary>
    /// 波の狙い方で着弾点を選ぶ。足場の上面を下向きのRayで調べ、無ければ選び直す。
    /// </summary>
    /// <param name="wave">落とす波</param>
    /// <returns>着弾点。選べなければnull</returns>
    private Vector3? Landing(DragonMeteorWave wave) {

        for (int attempt = 0; attempt < 8; ++attempt) {

            Vector3 point = wave.Target == DragonMeteorTarget.Player ? AroundPlayer(wave.Scatter, attempt) : SomewhereOnStage();
            if (_owner.Projectiles.ProbeGround(new Vector3(point.X, 0.0f, point.Z), 20.0f) is float ground) {

                return new Vector3(point.X, ground, point.Z);

            }

        }

        return null;

    }
    /// <summary>
    /// プレイヤーの足元から半径scatter以内のどこかを返す。最初の候補ほど足元に近い。
    /// </summary>
    /// <param name="scatter">ばらつかせる半径（m）</param>
    /// <param name="attempt">選び直した回数</param>
    /// <returns>候補の水平位置</returns>
    private Vector3 AroundPlayer(float scatter, int attempt) {

        Vector3 feet = _owner.Target.Position;
        float radius = scatter * MathF.Sqrt(_random.NextSingle()) * (attempt == 0 ? 1.0f : 1.0f / attempt);
        Vector3 direction = GameMath.DirectionFromYaw(_random.NextSingle() * 360.0f);
        return feet + direction * radius;

    }
    /// <summary>
    /// 中央の床か、どれかの回廊の幅の中のどこかを返す。
    /// </summary>
    /// <returns>候補の水平位置</returns>
    private Vector3 SomewhereOnStage() {

        float radius;
        if (_lanes.Lanes.Count == 0 || _random.NextSingle() < _settings.CenterShare) {

            radius = _lanes.CenterRadius * _settings.CenterReach * MathF.Sqrt(_random.NextSingle());

        }
        else {

            DragonLane lane = _lanes.Lanes[_random.Next(_lanes.Lanes.Count)];
            radius = float.Lerp(lane.Inner + 0.5f, lane.Outer - 0.5f, _random.NextSingle());

        }

        Vector3 direction = GameMath.DirectionFromYaw(_random.NextSingle() * 360.0f);
        return new Vector3(_lanes.Center[0], 0.0f, _lanes.Center[1]) + direction * radius;

    }

}
