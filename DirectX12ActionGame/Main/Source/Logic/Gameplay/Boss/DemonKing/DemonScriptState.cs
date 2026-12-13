using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王戦の演出を台本（BossCinematicScript）で再生する状態。プレイヤーの操作と被弾を止め、ボスへのロックオンを一時的に外す。
/// 台本の合図ごとの処理と、終わった時の遷移は生成元から受け取る。登場・剣を吹き飛ばす・覚醒・裁きなどの各場面で使う。
/// </summary>
internal sealed class DemonScriptState : IBossState {

    /// <summary>
    /// 状態の表示名を保持する。
    /// </summary>
    private readonly string _displayName;
    /// <summary>
    /// 再生する台本を、呼ぶたびに返す関数を保持する。場面の中で台本を選び直す場合（回復か裁きか）もここで決める。
    /// </summary>
    private readonly Func<BossController, BossCinematicScript> _script;
    /// <summary>
    /// 台本の座標系（原点と正面）を返す関数を保持する。
    /// </summary>
    private readonly Func<BossController, (Vector3 Origin, Vector3 Forward)> _frame;
    /// <summary>
    /// 毎Frameの台本の進行の後に呼ぶ処理を保持する。合図の通過を見て表示を切り替える。
    /// </summary>
    private readonly Action<BossController, BossCinematicPlayer>? _onTick;
    /// <summary>
    /// 台本の終わりに呼ぶ処理を保持する。次の状態へ切り替える。
    /// </summary>
    private readonly Action<BossController> _onFinished;
    /// <summary>
    /// 始める時に、Break・スキルの領域・デバフまで消すかを保持する。falseなら位置の拘束だけを解く。
    /// </summary>
    private readonly bool _clearEffects;

    /// <summary>
    /// 再生中の台本を保持する。
    /// </summary>
    private BossCinematicPlayer? _cinematic;
    /// <summary>
    /// 始める前にプレイヤーがこのボスをロックオンしていたかを保持する。終わりに戻す。
    /// </summary>
    private LockOnTarget? _relock;
    /// <summary>
    /// 始める前のプレイヤーとボスの押し合いの有無を保持する。
    /// </summary>
    private (bool Player, bool Boss) _separation;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    public string DisplayName => _displayName;
    /// <summary>
    /// 演出の間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 演出の間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 演出の間は段階の気を保つ。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hold;

    /// <summary>
    /// 再生中の台本の時刻を取得する。再生していなければ-1。
    /// </summary>
    internal float Time => _cinematic?.Time ?? -1.0f;

    /// <summary>
    /// 場面の表示名・台本・座標系・合図の処理・終わりの処理を受け取る。
    /// </summary>
    /// <param name="displayName">状態の表示名</param>
    /// <param name="script">再生する台本を返す関数</param>
    /// <param name="frame">台本の座標系を返す関数</param>
    /// <param name="onTick">毎Frameの合図の処理</param>
    /// <param name="onFinished">台本の終わりの処理</param>
    /// <param name="clearEffects">Break・領域・デバフまで消すならtrue</param>
    internal DemonScriptState(string displayName, Func<BossController, BossCinematicScript> script,
        Func<BossController, (Vector3 Origin, Vector3 Forward)> frame, Action<BossController, BossCinematicPlayer>? onTick,
        Action<BossController> onFinished, bool clearEffects = true) {

        _displayName = displayName;
        _script = script;
        _frame = frame;
        _onTick = onTick;
        _onFinished = onFinished;
        _clearEffects = clearEffects;

    }

    /// <summary>
    /// 攻撃と判定を止め、プレイヤーの操作と被弾を止めて台本を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ScriptedInvulnerable = true;
        owner.ActionPrompt = null;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        // 台本の経路で動かすので、拘束と拘束する領域を先に消す。
        if (_clearEffects) {

            owner.ClearEncounterEffects();

        }
        else {

            owner.ReleaseRestraints();

        }

        LockOnTarget? self = owner.GameObject.GetComponent<LockOnTarget>();
        _relock = self is not null && ReferenceEquals(owner.Player.LockOnTarget, self) ? self : null;
        if (self is not null) {

            self.Suspended = true;

        }

        PlayerController player = owner.Player;
        player.SetControlLocked(true);
        player.SetCinematicPose(true);
        player.ExternallyInvulnerable = true;
        _separation = (player.BodySeparationEnabled, owner.BodySeparationEnabled);
        player.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;
        (Vector3 origin, Vector3 forward) = _frame(owner);
        _cinematic = new BossCinematicPlayer(owner, _script(owner));
        _cinematic.Begin(forward, origin);

    }
    /// <summary>
    /// 台本を実時間で進め、合図を処理し、終わったら次の状態へ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数（台本は実時間で進める）</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (_cinematic is not { } cinematic) {

            return;

        }

        cinematic.Tick(owner.RealDelta);
        _onTick?.Invoke(owner, cinematic);
        if (ReferenceEquals(_cinematic, cinematic) && cinematic.Finished) {

            End(owner);
            _onFinished(owner);

        }

    }
    /// <summary>
    /// 台本を止め、プレイヤーの操作と被弾、ロックオンを戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) => End(owner);

    /// <summary>
    /// 台本を止めて、借りていた操作・被弾・押し合い・ロックオンを戻す。二度呼んでも一度だけ戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void End(BossController owner) {

        if (_cinematic is null) {

            return;

        }

        _cinematic.Dispose();
        _cinematic = null;
        owner.ScriptedInvulnerable = false;
        PlayerController player = owner.Player;
        player.BodySeparationEnabled = _separation.Player;
        owner.BodySeparationEnabled = _separation.Boss;
        player.SetCinematicPose(false);
        player.SetExpressionOverride(null);
        player.Motor.SuspendGravity = false;
        player.ExternallyInvulnerable = false;
        player.SetControlLocked(false);
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = false;

        }

        if (_relock is not null && player.IsAlive && owner.GameObject.ActiveInHierarchy) {

            player.SetLockOnTarget(_relock);

        }

        _relock = null;
        owner.ReleaseCameraDirector();

    }

}
