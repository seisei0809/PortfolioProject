using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中の光線の押し合いを進め、QTEの結果に応じてフィニッシャーか被弾後の戦闘再開へ遷移する。
/// </summary>
internal sealed class DragonBeamClashState : IBossState {

    /// <summary>
    /// この状態を所有するドラゴン。共通の状態機械へ渡す前に生成元で確定する。
    /// </summary>
    private readonly DragonBossController _dragon;

    /// <summary>
    /// せめぎあいの設定を保持する。
    /// </summary>
    private readonly BeamClashSettings _settings;
    /// <summary>
    /// 導入の台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _intro;
    /// <summary>
    /// 押し合いの間に繰り返すカメラのショットを保持する。
    /// </summary>
    private readonly BossCinematicScript _loop;
    /// <summary>
    /// 今の段階を保持する。
    /// </summary>
    private Step _step;
    /// <summary>
    /// 導入の再生を保持する。
    /// </summary>
    private BossCinematicPlayer? _cinematic;
    /// <summary>
    /// 押し合いの間のカメラを保持する。
    /// </summary>
    private CinematicShotCamera? _camera;
    /// <summary>
    /// せめぎあいのゲージを保持する。
    /// </summary>
    private ClashModel? _model;
    /// <summary>
    /// 連打の入力を保持する。
    /// </summary>
    private QteInput? _input;
    /// <summary>
    /// 火の息の流れを保持する。
    /// </summary>
    private BeamClashStream<EffekseerInstance>? _fire;
    /// <summary>
    /// 妖精の光線の流れを保持する。
    /// </summary>
    private BeamClashStream<NativeParticleEffect>? _fairies;
    /// <summary>
    /// 口元の炎を保持する。
    /// </summary>
    private EffekseerInstance? _mouth;
    /// <summary>
    /// ぶつかる点のエフェクトを保持する。
    /// </summary>
    private EffekseerInstance? _contact;
    /// <summary>
    /// 手元に集まる妖精を保持する。
    /// </summary>
    private NativeParticleEffect? _hand;
    /// <summary>
    /// 段階の開始からの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 押した時に足したカメラの揺れを保持する。
    /// </summary>
    private float _pressShake;
    /// <summary>
    /// 表示しているぶつかる点の割合を保持する。ゲージへ滑らかに追い付かせる。
    /// </summary>
    private float _contactRatio;
    /// <summary>
    /// 次に押し合いの音を鳴らすまでの残り秒数を保持する。
    /// </summary>
    private float _beatCountdown;
    /// <summary>
    /// これまでに押し負けた回数を保持する。押し戻しの速さに使う。
    /// </summary>
    private int _failures;
    /// <summary>
    /// 演出の座標系の原点（プレイヤーの足元）を保持する。
    /// </summary>
    private Vector3 _frameOrigin;
    /// <summary>
    /// 演出の座標系の正面を保持する。
    /// </summary>
    private Vector3 _frameForward = Vector3.UnitZ;
    /// <summary>
    /// QTEを進めているボスを保持する。カメラの基準に使う。
    /// </summary>
    private BossController? _owner;
    /// <summary>
    /// 演出前のプレイヤーとボスの押し合いの設定を保持する。
    /// </summary>
    private (bool Player, bool Boss) _separation;

    /// <summary>
    /// QTEの表示名を取得する。
    /// </summary>
    public string DisplayName => _step switch { Step.Intro => "ClashIntro", Step.Clash => "Clash", _ => "ClashResult" };
    /// <summary>
    /// QTEの間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// QTEの間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// QTEの間は段階の気をそのまま保つ。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hold;
    /// <summary>
    /// 押し合いの入力中だけを戦闘時間に数える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>数えるならtrue</returns>
    public bool CountsBattleTime(BossController owner) => _step == Step.Clash && _model is { IntroActive: false };

    /// <summary>
    /// 押し合いのゲージを取得する。押し合いの前はnull。
    /// </summary>
    internal ClashModel? Model => _model;
    /// <summary>
    /// これまでに押し負けた回数を取得する。
    /// </summary>
    internal int Failures => _failures;

    /// <summary>
    /// 設定と台本を受け取る。
    /// </summary>
    /// <param name="dragon">状態を所有するドラゴン</param>
    /// <param name="settings">せめぎあいの設定</param>
    /// <param name="intro">導入の台本</param>
    /// <param name="loop">押し合いの間のカメラのショット</param>
    internal DragonBeamClashState(DragonBossController dragon, BeamClashSettings settings, BossCinematicScript intro, BossCinematicScript loop) {

        _dragon = dragon;

        _settings = settings;
        _intro = intro;
        _loop = loop;

    }
    /// <summary>
    /// 攻撃を止め、プレイヤーを地面へ下ろして操作を止め、導入を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _owner = owner;
        owner.ScriptedInvulnerable = true;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        // 演出の経路で動かすので、ブラックホール等の拘束を先に解く。炎の蓄積とBreakは勝った時に消す。
        owner.ReleaseRestraints();
        PlayerController player = owner.Player;
        player.SetControlLocked(true);
        player.ExternallyInvulnerable = true;
        player.Motor.SuspendGravity = true;
        _separation = (player.BodySeparationEnabled, owner.BodySeparationEnabled);
        player.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;
        // 跳んでいる途中でも、足場の上へ下ろしてから構えさせる。回廊の隙間の上なら中央側の足場へ移す。
        _frameOrigin = _dragon.Footing.FloorCenter;
        BossCinematicFooting.Settle(owner, _frameOrigin);
        _frameForward = GameMath.FlatDirection(owner.Position - _frameOrigin, 1.0e-3f, player.Forward);
        player.Motor.FaceImmediately(_frameForward);
        _cinematic = new BossCinematicPlayer(owner, _intro);
        _cinematic.Begin(_frameForward, _frameOrigin);
        _step = Step.Intro;
        _elapsed = 0.0f;
        _model = null;

    }
    /// <summary>
    /// 導入・押し合い・決着を進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        float delta = owner.RealDelta;
        _elapsed += delta;
        switch (_step) {

            case Step.Intro:
                _cinematic?.Tick(delta);
                if (_cinematic is { Finished: true }) {

                    BeginClash(owner);

                }

                break;
            case Step.Clash:
                TickClash(owner, delta);
                break;
            default:
                if (_elapsed >= _settings.LoseSeconds) {

                    ReturnToBattle(owner);

                }

                break;

        }

    }
    /// <summary>
    /// 表示・カメラ・操作・無敵を戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        StopVisuals(owner);
        _cinematic?.Dispose();
        _cinematic = null;
        if (_camera is not null) {

            owner.CameraRig?.ReleaseDirector(_camera);
            _camera = null;

        }

        owner.Clash = null;
        owner.ScriptedInvulnerable = false;
        owner.Player.Motor.SuspendGravity = false;
        owner.Player.BodySeparationEnabled = _separation.Player;
        owner.BodySeparationEnabled = _separation.Boss;
        owner.Player.SetCinematicPose(false);
        owner.Player.SetExpressionOverride(null);
        owner.Player.ExternallyInvulnerable = false;
        owner.Player.SetControlLocked(false);

    }
    /// <summary>
    /// 押し合いの決着の位置（ぶつかる点）を照明へ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>ぶつかる点</returns>
    public Vector3? LightContact(BossController owner) => _step == Step.Clash ? Contact(owner) : null;
    /// <summary>
    /// アニメーションの更新後に、口と手の位置へ光線とぶつかる点を合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void LateSync(BossController owner) {

        if (_step != Step.Clash) {

            return;

        }

        Vector3 mouth = Mouth(owner);
        Vector3 hand = Hand(owner);
        Vector3 contact = Contact(owner);
        owner.Effects.Move(_mouth, mouth);
        owner.Effects.Move(_contact, contact);
        _hand?.SetPosition(hand.X, hand.Y, hand.Z);
        _fire?.Tick(mouth, contact, owner.RealDelta);
        _fairies?.Tick(hand, contact, owner.RealDelta);

    }

    /// <summary>
    /// 導入を終え、カメラを押し合いのショットへ切り替えて、光線とゲージを出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginClash(BossController owner) {

        _cinematic?.Dispose();
        _cinematic = null;
        _step = Step.Clash;
        _elapsed = 0.0f;
        _contactRatio = 0.5f;
        PlayerController player = owner.Player;
        player.SetCinematicPose(true);
        player.PlayPose(_settings.PlayerClip);
        player.SetExpressionOverride("fierce");
        owner.Animator.Play(new AnimationPlayback() { Clip = _settings.BossClip, Restart = true, Loop = true, Speed = 1.0f });
        _model = new ClashModel(_failures);
        _input = QteInputRegistry.Create(_settings);
        _input.Prepare(_model);
        _model.BeginIntro(_settings.IntroSeconds);
        owner.Clash = _model;
        string element = BossCinematicPlayer.ElementName(player.Element);
        string fairy = _settings.FairyEffect.Replace("{Element}", element, StringComparison.Ordinal);
        Vector3 mouth = Mouth(owner);
        Vector3 hand = Hand(owner);
        _mouth = owner.Effects.Spawn(_settings.MouthEffect, mouth);
        _contact = owner.Effects.Spawn(_settings.ContactEffect, Contact(owner), Vector3.Zero, _settings.ContactScale);
        _hand = owner.CreateCinematicParticle(_settings.HandEffect.Replace("{Element}", element, StringComparison.Ordinal), hand);
        _fire = new BeamClashStream<EffekseerInstance>(at => owner.Effects.Spawn(_settings.FireEffect, at, Vector3.Zero, _settings.FireScale),
            (item, at) => owner.Effects.Move(item, at), item => owner.Effects.Stop(item), _settings.FireInterval, _settings.FireSpeed);
        _fairies = new BeamClashStream<NativeParticleEffect>(at => {

            NativeParticleEffect particle = owner.CreateCinematicParticle(fairy, at);
            particle.SetScale(_settings.FairyScale);
            return particle;

        }, (item, at) => item.SetPosition(at.X, at.Y, at.Z), item => item.Dispose(), _settings.FairyInterval, _settings.FairySpeed);
        _camera = new CinematicShotCamera(_loop.Shots, () => (player.Position, player.Forward), () => (owner.Position, owner.Forward), Anchor);
        owner.CameraRig?.SetDirector(_camera);
        PlaySound(owner, _settings.ClashSound, Contact(owner));
        _beatCountdown = _settings.BeatSeconds;

    }
    /// <summary>
    /// 連打を読み、ゲージとカメラの揺れを進め、決着したら結果へ進む。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="delta">このFrameの実時間の秒数</param>
    private void TickClash(BossController owner, float delta) {

        if (_model is null || _input is null) {

            return;

        }

        TickBeat(owner, delta);
        ClashInput input = _dragon.ClashInputReader.Read();
        _model.Gamepad = input.Gamepad;
        _model.Advance(delta, _settings.PulseDecayPerSecond);
        if (_model.IntroActive) {

            _model.TickIntro(delta);

        }
        else {

            _input.Update(_model, input, delta);
            if (input.AttackPressed) {

                _pressShake = _settings.PressShake;
                owner.Sounds?.Play("qte_press", Contact(owner));

            }

        }

        float target = float.Lerp(_settings.ContactAtLose, _settings.ContactAtWin, Math.Clamp(_model.Gauge, 0.0f, 1.0f));
        _contactRatio = float.Lerp(_contactRatio, target, Math.Clamp(delta * 8.0f, 0.0f, 1.0f));
        _pressShake = Math.Max(0.0f, _pressShake - delta * 0.6f);
        if (_camera is not null) {

            float cycle = _loop.Duration;
            _camera.Time = _elapsed % cycle;
            _camera.ExtraShake = _settings.HoldShake + _pressShake;

        }

        owner.Player.Motor.FaceImmediately(_frameForward);
        if (_model.Succeeded) {

            Win(owner);

        }
        else if (_model.Failed || !owner.Target.IsAlive) {

            Lose(owner);

        }

    }
    /// <summary>
    /// 押し切った。光線と決着の爆発を残したまま、フィニッシャーへ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void Win(BossController owner) {

        owner.Effects.Spawn(_settings.BlastEffect, Mouth(owner), Vector3.Zero, _settings.WinBlastScale);
        PlaySound(owner, _settings.WinSound, Mouth(owner));
        _failures = 0;
        owner.ClearEncounterEffects();
        owner.EnterFinisher();

    }
    /// <summary>
    /// 押し負けた。プレイヤーの所で爆発させて被弾させ、ボスのHPを少し戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void Lose(BossController owner) {

        Vector3 blast = owner.Player.AimPoint;
        StopVisuals(owner);
        owner.Effects.Spawn(_settings.BlastEffect, blast, Vector3.Zero, 1.0f);
        PlaySound(owner, _settings.LoseSound, blast);
        if (owner.Target.IsAlive) {

            _failures++;
            owner.Player.ExternallyInvulnerable = false;
            owner.Player.SetCinematicPose(false);
            owner.Player.Motor.SuspendGravity = false;
        owner.Player.BodySeparationEnabled = _separation.Player;
        owner.BodySeparationEnabled = _separation.Boss;
            owner.Target.ReceiveDamage(new DamageInfo() { Source = owner, Damage = owner.ResolveStrikeDamage(_settings.LoseDamageKey),
                Knockback = -_frameForward * _settings.LoseKnockback, HitStop = _settings.LoseHitStop });
            owner.Health.Set(Math.Min(owner.Health.Maximum, owner.Health.Current + owner.Health.Maximum * _settings.RecoverRatio));

        }

        owner.Clash = null;
        _step = Step.Result;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// 負けた後、カメラと操作を戻して戦闘へ戻る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void ReturnToBattle(BossController owner) {

        owner.NextRecovery = owner.Phase.RecoverySeconds;
        owner.ChangeState(owner.IdleState);
        owner.ReleaseCameraDirector();

    }
    /// <summary>
    /// 押し合いの間、設定した間隔でぶつかる点から音を鳴らす。遅れたFrameでも1回だけ鳴らし、余りを次の間隔へ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="delta">このFrameの実時間の秒数</param>
    private void TickBeat(BossController owner, float delta) {

        if (_settings.BeatSound.Length == 0) {

            return;

        }

        _beatCountdown -= delta;
        if (_beatCountdown > 0.0f) {

            return;

        }

        PlaySound(owner, _settings.BeatSound, Contact(owner));
        _beatCountdown = Math.Max(_beatCountdown + _settings.BeatSeconds, 0.0f);

    }
    /// <summary>
    /// 音のIDが指定されていれば、指定位置から鳴らす。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="sound">音のID。空文字なら鳴らさない</param>
    /// <param name="position">鳴らすWorld位置</param>
    private static void PlaySound(BossController owner, string sound, Vector3 position) {

        if (sound.Length > 0) {

            owner.Sounds?.Play(sound, position);

        }

    }
    /// <summary>
    /// 光線・口元・手元・ぶつかる点の表示を止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void StopVisuals(BossController owner) {

        _fire?.Dispose();
        _fire = null;
        _fairies?.Dispose();
        _fairies = null;
        owner.Effects.Stop(_mouth);
        _mouth = null;
        owner.Effects.Stop(_contact);
        _contact = null;
        _hand?.Dispose();
        _hand = null;

    }
    /// <summary>
    /// ドラゴンの口の位置を返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>口のWorld位置</returns>
    private Vector3 Mouth(BossController owner) => BossCinematicStage.Local(EffekseerSpawner.TryGetBoneWorldPosition(owner, _settings.MouthBone,
        out Vector3 bone) ? bone : owner.AimPoint, owner.Forward, _settings.MouthOffset);
    /// <summary>
    /// プレイヤーの手の位置を返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>手のWorld位置</returns>
    private Vector3 Hand(BossController owner) => BossCinematicStage.Local(EffekseerSpawner.TryGetBoneWorldPosition(owner.Player, _settings.HandBone,
        out Vector3 bone) ? bone : owner.Player.AimPoint, owner.Player.Forward, _settings.HandOffset);
    /// <summary>
    /// 手から口までの、今のぶつかる点を返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>ぶつかる点のWorld位置</returns>
    private Vector3 Contact(BossController owner) => Vector3.Lerp(Hand(owner), Mouth(owner), _contactRatio);
    /// <summary>
    /// カメラの拡張の基準を返す。
    /// </summary>
    /// <param name="anchor">基準</param>
    /// <returns>位置と水平の正面</returns>
    private (Vector3 Position, Vector3 Forward) Anchor(CinematicAnchor anchor) => anchor switch {

        CinematicAnchor.Frame => (_frameOrigin, _frameForward),
        CinematicAnchor.Center => (Vector3.Zero, _frameForward),
        CinematicAnchor.BossAim => (_owner?.AimPoint ?? Vector3.Zero, _owner?.Forward ?? _frameForward),
        _ => (_owner?.Player.AimPoint ?? Vector3.Zero, _owner?.Player.Forward ?? _frameForward)

    };

    /// <summary>
    /// QTEの段階。
    /// </summary>
    private enum Step {

        /// <summary>
        /// 叫んで上がり、口に光を溜める導入。
        /// </summary>
        Intro,
        /// <summary>
        /// 炎と光の押し合い。
        /// </summary>
        Clash,
        /// <summary>
        /// 押し負けた後の間。
        /// </summary>
        Result

    }

}
