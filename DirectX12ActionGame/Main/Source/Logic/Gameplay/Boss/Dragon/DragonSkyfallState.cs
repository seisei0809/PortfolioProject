using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 形態の区切りの演出・隕石の雨・ドラゴンの降下を進め、終了後にロックオンと通常戦闘を戻す。
/// </summary>
internal sealed class DragonSkyfallState : IBossState {

    /// <summary>
    /// この状態を所有するドラゴン。共通の状態機械へ渡す前に生成元で確定する。
    /// </summary>
    private readonly DragonBossController _dragon;

    /// <summary>
    /// 天墜の設定を保持する。
    /// </summary>
    private readonly DragonSkyfallSettings _settings;
    /// <summary>
    /// シネマティックの台本を保持する。
    /// </summary>
    private readonly DragonCinematicScript _script;
    /// <summary>
    /// 隕石の雨を保持する。
    /// </summary>
    private readonly DragonMeteorShower _shower;
    /// <summary>
    /// 再生中のシネマティックを保持する。
    /// </summary>
    private DragonCinematicPlayer? _cinematic;
    /// <summary>
    /// 今の段階を保持する。
    /// </summary>
    private Step _step;
    /// <summary>
    /// 段階の開始からの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 区切りの前にロックオンしていた相手（このドラゴン）を保持する。していなければnull。
    /// </summary>
    private LockOnTarget? _relock;
    /// <summary>
    /// 下り始めた位置を保持する。
    /// </summary>
    private Vector3 _descendFrom;
    /// <summary>
    /// 下りる先の位置を保持する。
    /// </summary>
    private Vector3 _descendTo;
    /// <summary>
    /// 区切りの前のプレイヤーの外からの無敵を保持する。
    /// </summary>
    private bool _playerInvulnerable;

    /// <summary>
    /// 区切りの表示名を取得する。
    /// </summary>
    public string DisplayName => _step switch { Step.Cinematic => "Skyfall", Step.Rain => "MeteorRain", _ => "Descend" };
    /// <summary>
    /// 区切りの間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 区切りの間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 隕石の雨の段階を進めているかを取得する。
    /// </summary>
    internal bool Raining => _step == Step.Rain;
    /// <summary>
    /// 出した隕石の数を取得する。
    /// </summary>
    internal int MeteorsLaunched => _shower.Launched;

    /// <summary>
    /// 設定・台本・隕石の雨を受け取る。
    /// </summary>
    /// <param name="dragon">状態を所有するドラゴン</param>
    /// <param name="settings">天墜の設定</param>
    /// <param name="script">シネマティックの台本</param>
    /// <param name="shower">隕石の雨</param>
    internal DragonSkyfallState(DragonBossController dragon, DragonSkyfallSettings settings, DragonCinematicScript script, DragonMeteorShower shower) {

        _dragon = dragon;

        _settings = settings;
        _script = script;
        _shower = shower;

    }
    /// <summary>
    /// 攻撃と弾を消し、ロックオンを預かってからシネマティックを始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ScriptedInvulnerable = true;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        // 演出の経路で動かすので、ブラックホール等の拘束と領域を先に消す。
        owner.ClearEncounterEffects();
        LockOnTarget? self = owner.GameObject.GetComponent<LockOnTarget>();
        _relock = self is not null && ReferenceEquals(owner.Player.LockOnTarget, self) ? self : null;
        if (self is not null) {

            self.Suspended = true;

        }

        _playerInvulnerable = owner.Player.ExternallyInvulnerable;
        owner.Player.ExternallyInvulnerable = true;
        owner.Player.SetControlLocked(true);
        // 跳んでいる途中に演出が始まっても、回廊の隙間へ落ちないよう足場の上へ下ろす。
        DragonCinematicFooting.Settle(owner, Vector3.Zero);
        _cinematic = new DragonCinematicPlayer(owner, _script);
        _cinematic.Begin();
        _shower.Restart();
        _step = Step.Cinematic;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// シネマティック・隕石の雨・下りてくる段階を進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        _elapsed += deltaSeconds;
        switch (_step) {

            case Step.Cinematic:
                TickCinematic(owner);
                break;
            case Step.Rain:
                TickRain(owner, deltaSeconds);
                break;
            default:
                TickDescend(owner);
                break;

        }

    }
    /// <summary>
    /// 途中で出た時（再戦・無効化）も、演出・操作・無敵・ロックオンの預かりを戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        EndCinematic(owner);
        owner.ScriptedInvulnerable = false;
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = false;

        }

    }

    /// <summary>
    /// シネマティックを進め、終わったら操作を戻して雨を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickCinematic(BossController owner) {

        if (_cinematic is null) {

            return;

        }

        _cinematic.Tick(owner.RealDelta);
        if (!_cinematic.Finished) {

            return;

        }

        EndCinematic(owner);
        owner.Animator.Play(new AnimationPlayback() { Clip = _settings.RainClip, Restart = false, Loop = true, Speed = 1.0f });
        _step = Step.Rain;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// 高空でプレイヤーの方を向いたまま隕石を落とし、全部落ちて少し待ったら下り始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    private void TickRain(BossController owner, float deltaSeconds) {

        owner.FaceTarget(90.0f * deltaSeconds);
        _shower.Tick(deltaSeconds);
        if (!_shower.AllLaunched || owner.Projectiles.ActiveCount > 0) {

            _elapsed = 0.0f;
            return;

        }

        if (_elapsed < _settings.RainTail) {

            return;

        }

        // プレイヤーと反対側の、外側の回廊のさらに外を回る低い飛ぶ高さへ下りる。
        float height = _dragon.Flight.OrbitHeight;
        Vector3 away = GameMath.FlatDirection(-owner.Target.Position, 1.0e-3f, owner.Forward);
        _descendFrom = owner.Position;
        _descendTo = away * _settings.DescendRadius + Vector3.UnitY * height;
        owner.Animator.Play(new AnimationPlayback() { Clip = _settings.DescendClip, Restart = true, Loop = false, Speed = 1.0f });
        _step = Step.Descend;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// 高空から飛ぶ高さまで滑らかに下り、下り切ったらロックオンを戻して第2段階を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickDescend(BossController owner) {

        float t = Math.Clamp(_elapsed / _settings.DescendSeconds, 0.0f, 1.0f);
        float eased = 1.0f - (1.0f - t) * (1.0f - t) * (1.0f - t);
        owner.Motor.Teleport(Vector3.Lerp(_descendFrom, _descendTo, eased));
        owner.FaceTarget(180.0f * owner.RealDelta);
        // 下りるClipが下り切る前に終わったら、最後の姿勢で翼が止まらないよう羽ばたきへ移す。
        if (owner.Animator.IsFinished) {

            owner.Animator.Play(new AnimationPlayback() { Clip = _settings.RainClip, Restart = false, Loop = true, Speed = 1.0f });

        }

        if (t < 1.0f) {

            return;

        }

        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = false;

        }

        if (_relock is not null && owner.Player.IsAlive) {

            owner.Player.SetLockOnTarget(_relock);

        }

        _relock = null;
        owner.ScriptedInvulnerable = false;
        owner.AdvanceStage();

    }
    /// <summary>
    /// シネマティックを終え、カメラ・時間の速さ・操作・プレイヤーの無敵を戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void EndCinematic(BossController owner) {

        if (_cinematic is null) {

            return;

        }

        _cinematic.Dispose();
        _cinematic = null;
        // 高空を見上げた構図のまま戻さず、プレイヤーの背後からステージの中央の方（地面の予告が見える高さ）へ向け直す。
        Vector3 toward = GameMath.Flat(-owner.Player.Position).LengthSquared() > 4.0f ? new Vector3(0.0f, owner.Player.Position.Y, 0.0f)
            : owner.Player.Position + owner.Player.Forward * 10.0f;
        owner.CameraRig?.AlignBehindPlayerTowards(toward);
        owner.Player.SetControlLocked(false);
        owner.Player.ExternallyInvulnerable = _playerInvulnerable;

    }

    /// <summary>
    /// 天墜の段階。
    /// </summary>
    private enum Step {

        /// <summary>
        /// 空へ上がって溜め、爆発するシネマティック。
        /// </summary>
        Cinematic,
        /// <summary>
        /// 隕石の雨。
        /// </summary>
        Rain,
        /// <summary>
        /// 高空から下りてくる。
        /// </summary>
        Descend

    }

}
