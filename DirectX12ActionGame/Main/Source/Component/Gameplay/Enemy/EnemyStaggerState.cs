using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾で怯み、押し出される。妖精のburstで長く怯んだ状態をBreakとして扱う。
/// </summary>
internal sealed class EnemyStaggerState : IState<TrainingEnemyController> {

    /// <summary>
    /// 押し出しに使うDamageを保持する。
    /// </summary>
    private DamageInfo _damage;
    /// <summary>
    /// 怯みの経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 押し出しの経過秒数を保持する。
    /// </summary>
    private float _knockbackElapsed;
    /// <summary>
    /// 怯みの長さを保持する。
    /// </summary>
    private float _duration;
    /// <summary>
    /// Breakとして扱う怯みの秒数を保持する。怯みに入るたびにProfileの値で更新する。
    /// </summary>
    private float _breakThreshold = float.MaxValue;

    /// <summary>
    /// 怯みの表示名を取得する。
    /// </summary>
    public string DisplayName => IsBreak ? "Break" : "Stagger";
    /// <summary>
    /// 状態自身の見た目をデータキーで選ぶ。
    /// </summary>
    public string VisualKey => IsBreak ? "break" : "normal";

    /// <summary>
    /// Breakとして表示する長さの怯みかを取得する。
    /// </summary>
    internal bool IsBreak => _duration >= _breakThreshold;

    /// <summary>
    /// 怯みの計測を始める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(TrainingEnemyController owner) {

        _elapsed = 0.0f;
        _knockbackElapsed = 0.0f;
        _breakThreshold = owner.BreakThreshold;

    }
    /// <summary>
    /// 押し出しを通常の怯み秒数の間にかけ、怯みの長さが過ぎたら接近へ戻る。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(TrainingEnemyController owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        float knockbackSeconds = MathF.Max(owner.StaggerSeconds, 0.01f);
        float previous = MathF.Min(_knockbackElapsed / knockbackSeconds, 1.0f);
        _knockbackElapsed += deltaSeconds;
        float current = MathF.Min(_knockbackElapsed / knockbackSeconds, 1.0f);
        float travelled = (1.0f - (1.0f - current) * (1.0f - current)) - (1.0f - (1.0f - previous) * (1.0f - previous));
        owner.Motor.MoveHorizontal(_damage.Knockback * travelled);
        _elapsed += deltaSeconds;
        if (_elapsed >= _duration) {

            owner.ChangeState(owner.ChaseState);

        }

    }
    /// <summary>
    /// 後始末はない。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(TrainingEnemyController owner) {

    }

    /// <summary>
    /// 次にEnterする被弾の内容と怯みの長さを設定する。
    /// </summary>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    /// <param name = "seconds">継続する時間の秒数</param>
    internal void Prepare(DamageInfo damage, float seconds) {

        _damage = damage;
        _duration = seconds;

    }
    /// <summary>
    /// 怯み中に再び被弾した時、押し出しをやり直し、残り時間が長い方の怯みを続ける。Breakは短い怯みで打ち切られない。
    /// </summary>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    /// <param name = "seconds">継続する時間の秒数</param>
    internal void Extend(DamageInfo damage, float seconds) {

        _damage = damage;
        _knockbackElapsed = 0.0f;
        float remaining = _duration - _elapsed;
        if (seconds > remaining) {

            _duration = seconds;
            _elapsed = 0.0f;

        }

    }

}
