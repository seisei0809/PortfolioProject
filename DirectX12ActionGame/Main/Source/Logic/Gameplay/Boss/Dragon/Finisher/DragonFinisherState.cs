using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中で最後のブレスを溜めるドラゴンへ、入力後に妖精を連射する。墜落と着地の台本から共通の勝利演出へつなぐ。
/// </summary>
internal sealed class DragonFinisherState : IBossState {

    /// <summary>
    /// この状態を所有するドラゴン。共通の状態機械へ渡す前に生成元で確定する。
    /// </summary>
    private readonly DragonBossController _dragon;

    /// <summary>
    /// 撃破の演出の設定を保持する。
    /// </summary>
    private readonly DragonFinisherSettings _settings;
    /// <summary>
    /// 撃破の演出の台本を保持する。
    /// </summary>
    private readonly DragonCinematicScript _script;
    /// <summary>
    /// 勝利の演出のTimelineを保持する。
    /// </summary>
    private readonly PlayerVictoryTimeline _victoryTimeline;
    /// <summary>
    /// 時間差で飛ばす妖精の発射と命中を保持する。
    /// </summary>
    private readonly DragonFinisherSwarm _swarm;
    /// <summary>
    /// ボタン待ちに入る台本時刻を保持する。
    /// </summary>
    private readonly float _inputAt;
    /// <summary>
    /// 妖精の集合を始める台本時刻を保持する。
    /// </summary>
    private readonly float _chargeAt;
    /// <summary>
    /// 最後の通常攻撃ボタンを押したかを保持する。
    /// </summary>
    private bool _released;
    /// <summary>
    /// 再生中の台本を保持する。
    /// </summary>
    private DragonCinematicPlayer? _cinematic;
    /// <summary>
    /// 勝利の演出を保持する。
    /// </summary>
    private PlayerVictorySequence? _victory;
    /// <summary>
    /// 既存の妖精の飛行を一時所有する演出を保持する。
    /// </summary>
    private DragonFinisherCompanions? _companions;
    /// <summary>
    /// 連射に押し戻される最後のブレスの表示を保持する。
    /// </summary>
    private DragonFinisherBreath? _breath;

    /// <summary>
    /// 撃破の表示名を取得する。
    /// </summary>
    public string DisplayName => "Defeated";
    /// <summary>
    /// 撃破の間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 撃破の間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 撃破の間は段階の気を消す。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;

    /// <summary>
    /// 台本を再生中かを取得する。
    /// </summary>
    internal bool Playing => _cinematic is not null;
    /// <summary>
    /// 台本の時刻を取得する。再生していなければ-1。
    /// </summary>
    internal float Time => _cinematic?.Time ?? -1.0f;
    /// <summary>
    /// 勝利の演出へ進んだかを取得する。
    /// </summary>
    internal bool Victory => _victory is not null;

    /// <summary>
    /// 設定を受け取り、台本と勝利のTimelineを読み、群れの合図が台本にあることを確かめる。
    /// </summary>
    /// <param name="dragon">状態を所有するドラゴン</param>
    /// <param name="settings">撃破の演出の設定</param>
    /// <param name="assets">Pack内のAssetの取得口</param>
    internal DragonFinisherState(DragonBossController dragon, DragonFinisherSettings settings, AssetManager assets) {

        _dragon = dragon;

        _settings = settings;
        _script = DragonCinematicScript.Load(assets, settings.Cinematic);
        _victoryTimeline = PlayerVictoryTimeline.Load(assets, settings.VictoryTimeline);
        _inputAt = _script.MarkerTime(settings.InputMarker)
            ?? throw new InvalidDataException($"{settings.Cinematic}に合図{settings.InputMarker}がありません。");
        _chargeAt = _script.MarkerTime(settings.ChargeMarker)
            ?? throw new InvalidDataException($"{settings.Cinematic}に集合開始の合図がありません。");
        SettingsValidation.Require(_chargeAt <= _inputAt, settings.Cinematic, "集合開始の合図は入力待ち以前に置いてください。");
        float release = _script.MarkerTime(settings.Swarm.ReleaseMarker)
            ?? throw new InvalidDataException($"{settings.Cinematic}に発射の合図がありません。");
        SettingsValidation.Require(release > _inputAt, settings.Cinematic, "発射の合図は入力待ちより後に置いてください。");
        SettingsValidation.Require(release + (settings.Swarm.Count - 1) * settings.Swarm.Interval + settings.Swarm.FlightSeconds < _script.Duration,
            settings.Cinematic, "最後の妖精が台本の終了までに届くようにしてください。");
        SettingsValidation.Require(_script.MarkerTime(settings.ReleaseHoldMarker) is float hold && hold >= _inputAt && hold <= release,
            settings.Cinematic, "放出姿勢の保持は入力待ち以降、妖精の発射までに置いてください。");
        _swarm = new DragonFinisherSwarm(settings.Swarm, release);

    }
    /// <summary>
    /// 攻撃を止め、プレイヤーの操作と重力を止めて台本を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _released = false;
        owner.ActionPrompt = null;
        owner.ScriptedInvulnerable = true;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        owner.Clash = null;
        PlayerController player = owner.Player;
        player.SetControlLocked(true);
        player.ExternallyInvulnerable = true;
        player.Motor.SuspendGravity = true;
        player.SetCinematicPose(true);
        player.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;
        _cinematic = new DragonCinematicPlayer(owner, _script);
        _cinematic.Begin();
        _companions = new DragonFinisherCompanions(owner, _settings.Swarm, _swarm.ReleaseTime);
        _breath = new DragonFinisherBreath(owner, _settings.Breath, _swarm.FirstImpact,
            _swarm.FirstImpact + (_settings.Swarm.Count - 1) * _settings.Swarm.Interval);

    }
    /// <summary>
    /// 台本と群れを進め、台本が終わったら勝利の演出へ進める。ピースを見せたらHPを0にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (_cinematic is not null) {

            // 台本だけを止め、羽ばたき・妖精の集合・入力は継続する。
            _cinematic.Tick(owner.RealDelta, _released ? null : _inputAt);
            if (!_released && _cinematic.Time >= _inputAt) {

                ClashInput input = _dragon.ClashInputReader.Read();
                float[] offset = _settings.PromptOffset;
                owner.ActionPrompt = new BossActionPrompt(new Vector2(offset[0], offset[1]), input.Gamepad);
                if (input.AttackPressed) {

                    _released = true;
                    owner.ActionPrompt = null;

                }

            }
            if (_cinematic.Passed(_settings.ReleaseHoldMarker)) {

                owner.Player.HoldPose(_settings.ReleaseClip, _settings.ReleasePoseAt);

            }
            // 中央へ降り立ったら位置の上書きを終え、重力と接地を先に確定させる（片膝の姿勢が床へ沈まないように）。
            if (_cinematic.PlayerPathEnded && owner.Player.Motor.SuspendGravity) {

                owner.Player.Motor.SuspendGravity = false;
                owner.Player.Motor.StepVertical(owner.RealDelta);

            }

            owner.Player.Sounds?.SetLoop(_settings.ChargeSound, owner.Player,
                _cinematic.Time >= _chargeAt && _cinematic.Time < _swarm.FirstImpact
                && (!_released || _cinematic.Time >= _swarm.ReleaseTime), owner.Player.AimPoint);
            _swarm.Tick(owner, _cinematic.Time);
            _breath?.Tick(owner, _cinematic.Time);
            if (_cinematic.Camera is { } camera) {

                camera.ExtraShake = _swarm.HitShake;

            }

            if (_cinematic.Finished) {

                BeginVictory(owner);

            }

            return;

        }

        _victory?.Tick(owner.RealDelta);
        if (_victory is { PeaceShown: true } && owner.IsAlive) {

            owner.Health.Set(0);

        }

    }
    /// <summary>
    /// 台本・群れ・勝利の演出を止め、プレイヤーの操作などを戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        owner.Player.SetCinematicPaused(false);
        owner.Player.Sounds?.SetLoop(_settings.ChargeSound, owner.Player, false);
        _swarm.Dispose();
        _companions?.Dispose();
        _companions = null;
        _breath?.Dispose();
        _breath = null;
        owner.ActionPrompt = null;
        _cinematic?.Dispose();
        _cinematic = null;
        _victory?.Dispose();
        _victory = null;
        owner.ScriptedInvulnerable = false;
        owner.BodySeparationEnabled = true;
        PlayerController player = owner.Player;
        player.BodySeparationEnabled = true;
        player.SetCinematicPose(false);
        player.SetExpressionOverride(null);
        player.Motor.SuspendGravity = false;
        player.ExternallyInvulnerable = false;
        player.SetControlLocked(false);

    }
    /// <summary>
    /// Nativeの姿勢更新後、演出に借りた妖精を同じFrameの集合点へ同期する。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    public void LateSync(BossController owner) {

        if (_cinematic is { } cinematic) {

            _companions?.Sync(owner, cinematic.Time);

        }

    }

    /// <summary>
    /// 台本を終え、降り立ったプレイヤーで共通の勝利の演出を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginVictory(BossController owner) {

        owner.Player.SetCinematicPaused(false);
        owner.Player.Sounds?.SetLoop(_settings.ChargeSound, owner.Player, false);
        _swarm.Dispose();
        _companions?.Dispose();
        _companions = null;
        _breath?.Dispose();
        _breath = null;
        owner.ActionPrompt = null;
        _cinematic?.Dispose();
        _cinematic = null;
        owner.Player.Motor.SuspendGravity = false;
        _victory = new PlayerVictorySequence(owner.Player, owner.CameraRig, _victoryTimeline);
        _victory.Start(approach: true);

    }
}
