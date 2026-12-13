using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王（神）の瞬間移動。姿を消して次の位置へ現れることを、1回または偽の位置を挟んだ3回くり返す。
/// 戦闘の移動と、演出の前に中央へ戻る移動の両方で使う。
/// </summary>
internal sealed class DemonGodWarp {

    /// <summary>
    /// 瞬間移動の設定を保持する。
    /// </summary>
    private readonly DemonGodWarpSettings _settings;
    /// <summary>
    /// 順に現れる位置を保持する。最後が目標。
    /// </summary>
    private readonly List<Vector3> _stops = [];
    /// <summary>
    /// 次の位置へ移るまでの秒数を保持する。
    /// </summary>
    private float _interval;
    /// <summary>
    /// 始めてからの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 次に現れる位置の番号を保持する。
    /// </summary>
    private int _next;
    /// <summary>
    /// 姿を消しているかを保持する。
    /// </summary>
    private bool _hidden;

    /// <summary>
    /// 瞬間移動の途中かを取得する。
    /// </summary>
    internal bool Active { get; private set; }

    /// <summary>
    /// 設定を受け取る。
    /// </summary>
    /// <param name="settings">瞬間移動の設定</param>
    internal DemonGodWarp(DemonGodWarpSettings settings) => _settings = settings;

    /// <summary>
    /// プレイヤーから離れた移動先を選び、1回または3回の瞬間移動を始める。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <returns>移動先があって始めたか</returns>
    internal bool TryBegin(DemonGodBossController god) {

        List<Vector3> places = _settings.Places(god.ArenaCenter).Where(place => GameMath.Flat(place - god.Position).Length() > 3.0f).ToList();
        List<Vector3> goals = places.Where(place => {

            float distance = GameMath.Flat(place - god.Target.Position).Length();
            return distance >= _settings.MinimumDistance && distance <= _settings.MaximumDistance;

        }).ToList();
        if (goals.Count == 0) {

            return false;

        }

        Vector3 goal = goals[Random.Shared.Next(goals.Count)];
        List<Vector3> stops = [];
        if (Random.Shared.NextSingle() < _settings.TripleChance) {

            Vector3[] decoys = places.Where(place => place != goal).ToArray();
            Random.Shared.Shuffle(decoys);
            stops.AddRange(decoys.Take(2));

        }

        stops.Add(goal);
        Begin(stops, _settings.Seconds);
        return true;

    }
    /// <summary>
    /// 演出のために、指定の位置へ1回の瞬間移動を始める。既に居る時は始めない。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <param name="place">移動先の足元</param>
    /// <returns>始めたか</returns>
    internal bool TryBeginReturn(DemonGodBossController god, Vector3 place) {

        Finish(god);
        if ((place - god.Position).Length() < 0.3f) {

            return false;

        }

        Begin([place], _settings.ReturnSeconds);
        return true;

    }
    /// <summary>
    /// 瞬間移動を進める。1回ごとに消え、次の位置へ現れ、区間の残りは姿を見せて止まる。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    internal void Tick(DemonGodBossController god, float deltaSeconds) {

        if (!Active) {

            return;

        }

        _elapsed += deltaSeconds;
        if (_hidden && _elapsed >= (_next - 1) * _interval + _settings.HiddenSeconds) {

            Show(god);

        }

        if (!_hidden && _next < _stops.Count && _elapsed >= _next * _interval) {

            Hide(god, _stops[_next++]);

        }

        if (!_hidden && _next == _stops.Count && _elapsed >= _interval * _stops.Count) {

            Active = false;

        }

    }
    /// <summary>
    /// 途中で止められた時に、最後の目標で姿を見せて終える。
    /// </summary>
    /// <param name="god">動かすボス</param>
    internal void Finish(DemonGodBossController god) {

        if (!Active) {

            return;

        }

        if (_next < _stops.Count) {

            Hide(god, _stops[^1]);

        }

        if (_hidden) {

            Show(god);

        }

        Active = false;

    }

    /// <summary>
    /// 現れる位置と秒数を決めて始める。
    /// </summary>
    /// <param name="stops">順に現れる位置</param>
    /// <param name="seconds">1回の瞬間移動にかける秒数</param>
    private void Begin(IEnumerable<Vector3> stops, float seconds) {

        _stops.Clear();
        _stops.AddRange(stops);
        _interval = seconds;
        _elapsed = 0.0f;
        _next = 0;
        _hidden = false;
        Active = true;

    }
    /// <summary>
    /// 姿を消し、次の位置へ移ってプレイヤーの方を向く。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <param name="place">次の位置の足元</param>
    private void Hide(DemonGodBossController god, Vector3 place) {

        Spawn(god, _settings.VanishEffect);
        if (_settings.Sound.Length > 0) {

            god.Sounds?.Play(_settings.Sound, god.AimPoint);

        }

        god.SetBodyRendering(false);
        god.Motor.Teleport(place + Vector3.UnitY * god.FootOffset);
        god.Motor.FaceImmediately(GameMath.FlatDirection(god.Target.Position - place, 1.0e-3f, god.Forward));
        _hidden = true;

    }
    /// <summary>
    /// 今の位置で姿を見せる。
    /// </summary>
    /// <param name="god">動かすボス</param>
    private void Show(DemonGodBossController god) {

        god.SetBodyRendering(true);
        Spawn(god, _settings.AppearEffect);
        _hidden = false;

    }
    /// <summary>
    /// 体の高さへエフェクトを出す。
    /// </summary>
    /// <param name="god">動かすボス</param>
    /// <param name="effect">エフェクトのPath</param>
    private void Spawn(DemonGodBossController god, string effect) =>
        god.Effects.Spawn(effect, god.Position + Vector3.UnitY * _settings.EffectHeight, Vector3.Zero, _settings.EffectScale);

}
