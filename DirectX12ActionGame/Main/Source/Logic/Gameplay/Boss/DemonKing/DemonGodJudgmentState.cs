using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態のピンチ（HPを削り切った時に一度だけ）。浮き上がってHPを全回復し、その場で光を溜めながら左右のトリガーの同時押しを待つ。
/// 押すとプレイヤーの覚醒の演出から光の刃の一閃へつながり、終わると戦闘へ戻る。猶予（limitSeconds）を過ぎると光球を投げ下ろし、着弾でプレイヤーが倒れる。
/// </summary>
internal sealed class DemonGodJudgmentState : IBossState {

    // 暗転と開眼に合わせて、最初のゲージを表示・充填する台本の合図。
    private const string GaugeStartMarker = "bladeGaugeStart";
    private const string GaugeFullMarker = "bladeGaugeFull";
    /// <summary>
    /// 状態を所有する第2形態を保持する。
    /// </summary>
    private readonly DemonGodBossController _god;
    /// <summary>
    /// 場面の設定を保持する。
    /// </summary>
    private readonly DemonGodJudgmentSettings _settings;
    /// <summary>
    /// 覚醒の台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _awaken;
    /// <summary>
    /// 光球を投げ下ろす台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _release;
    /// <summary>
    /// 暗転でゲージを表示する台本時刻を保持する。
    /// </summary>
    private readonly float _gaugeStartTime;
    /// <summary>
    /// 開眼でゲージが満タンになる台本時刻を保持する。
    /// </summary>
    private readonly float _gaugeFullTime;

    /// <summary>
    /// 現在の段階を保持する。
    /// </summary>
    private Step _step;
    /// <summary>
    /// 段階の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 回復を始めた時のHPを保持する。
    /// </summary>
    private float _healFrom;
    /// <summary>
    /// 回復を始めた時の足元の位置を保持する。
    /// </summary>
    private Vector3 _start;
    /// <summary>
    /// 体を包む光の取り込みのエフェクトを保持する。
    /// </summary>
    private EffekseerInstance? _charge;
    /// <summary>
    /// 頭上の光球のエフェクトを保持する。
    /// </summary>
    private EffekseerInstance? _orb;
    /// <summary>
    /// 再生中の覚醒の台本を保持する。
    /// </summary>
    private BossCinematicPlayer? _cinematic;
    /// <summary>
    /// 台本を光の刃の案内で止めているかを保持する。
    /// </summary>
    private bool _waitingBlade;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    public string DisplayName => _step switch { Step.Return => "Warp", Step.Heal => "DesperateHeal", Step.Charge => "JudgmentCharge", Step.Release => "JudgmentRelease", _ => "Awaken" };
    /// <summary>
    /// 回復と溜めの間は被弾の反応を受けない（体は止まらない）。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// Breakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 段階の気を保つ。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hold;
    /// <summary>
    /// 回復と溜めの間は戦闘中なので戦闘時間へ含める。覚醒の台本の間は含めない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>含めるならtrue</returns>
    public bool CountsBattleTime(BossController owner) => _step is Step.Heal or Step.Charge;

    /// <summary>
    /// 初回のゲージ量を台本の再生位置から求める。表示する区間の外ではnullを返す。
    /// </summary>
    internal float? FirstBladeGauge {
        get {

            if (_step != Step.Awaken || _cinematic is not { } cinematic || cinematic.Time < _gaugeStartTime || _god.Blade.Striking) {

                return null;

            }

            // 暗転を通過した更新では空のゲージを見せる。早送りで開眼まで進んだ場合は満タンを優先する。
            if (cinematic.Time < _gaugeFullTime && cinematic.Passed(GaugeStartMarker)) {

                return 0.0f;

            }

            return Math.Clamp((cinematic.Time - _gaugeStartTime) / (_gaugeFullTime - _gaugeStartTime), 0.0f, 1.0f);

        }
    }
    /// <summary>
    /// 覚醒の台本で、最初の一閃の入力を待っているかを取得する。
    /// </summary>
    internal bool WaitingForFirstBlade => _step == Step.Awaken && _waitingBlade;

    /// <summary>
    /// 設定を受け取り、覚醒の台本を読む。
    /// </summary>
    /// <param name="god">状態を所有する第2形態</param>
    /// <param name="settings">場面の設定</param>
    /// <param name="assets">Assetの取得口</param>
    internal DemonGodJudgmentState(DemonGodBossController god, DemonGodJudgmentSettings settings, AssetManager assets) {

        _god = god;
        _settings = settings;
        _awaken = BossCinematicScript.Load(assets, settings.Awaken);
        foreach (string marker in new[] { settings.AwakenMarker, settings.BladePromptMarker, "bladeSwing", "bladeHit" }) {

            SettingsValidation.Require(_awaken.MarkerTime(marker) is not null, settings.Awaken, $"合図{marker}がありません。");

        }

        _gaugeStartTime = _awaken.MarkerTime(GaugeStartMarker)
            ?? throw new InvalidDataException($"{settings.Awaken}にゲージ表示開始の合図がありません。");
        _gaugeFullTime = _awaken.MarkerTime(GaugeFullMarker)
            ?? throw new InvalidDataException($"{settings.Awaken}にゲージ満タンの合図がありません。");
        SettingsValidation.Require(_gaugeStartTime < _gaugeFullTime && _gaugeFullTime < _awaken.MarkerTime(settings.BladePromptMarker),
            settings.Awaken, "ゲージの表示開始、満タン、一閃の入力案内の順に合図を置いてください。");

        _release = BossCinematicScript.Load(assets, settings.Release);
        SettingsValidation.Require(_release.MarkerTime(settings.ImpactMarker) is not null, settings.Release, $"合図{settings.ImpactMarker}がありません。");

    }

    /// <summary>
    /// 攻撃と判定を止め、その場で光を取り込み始める。プレイヤーの操作は止めない。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ActionPrompt = null;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        owner.ClearEncounterEffects();
        _waitingBlade = false;
        // 別の場所へ移っていた時は、中央へ瞬間移動してから始める。
        if (_god.Warp.TryBeginReturn(_god, _god.ArenaCenter)) {

            _step = Step.Return;
            return;

        }

        BeginHeal(owner);

    }
    /// <summary>
    /// 回復・溜め・覚醒の台本を進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        switch (_step) {

            case Step.Return:
                _god.Warp.Tick(_god, deltaSeconds);
                if (!_god.Warp.Active) {

                    BeginHeal(owner);

                }

                break;
            case Step.Heal:
                TickHeal(owner, deltaSeconds);
                break;
            case Step.Charge:
                TickCharge(owner, deltaSeconds);
                break;
            case Step.Release:
                TickRelease(owner);
                break;
            default:
                TickAwaken(owner);
                break;

        }

    }
    /// <summary>
    /// 途中で抜ける時は、エフェクトと台本を止め、借りていた操作を戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        _god.Warp.Finish(_god);
        owner.ActionPrompt = null;
        owner.Sounds?.StopOwner(this);
        StopEffects();
        EndCinematic(owner);

    }

    /// <summary>
    /// 中央で光を取り込み始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginHeal(BossController owner) {

        _step = Step.Heal;
        _elapsed = 0.0f;
        _healFrom = owner.Health.Current;
        _start = owner.Motor.Position;
        owner.Motor.FaceImmediately(GameMath.FlatDirection(owner.Target.Position - owner.Position, 1.0e-3f, owner.Forward));
        owner.Animator.Play(new AnimationPlayback() { Clip = _settings.ChargeClip, Restart = true, Loop = false, Speed = 1.0f });
        _charge = owner.Effects.Spawn(_settings.ChargeEffect, owner.AimPoint);
        _orb = owner.Effects.Spawn(_settings.OrbEffect, OrbPoint(owner));
        SetSound(owner, _settings.HealSound, true);

    }
    /// <summary>
    /// 浮き上がってHPを上限へ近づけ、光を追従させる。回復し終えたら溜めへ進む。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数</param>
    private void TickHeal(BossController owner, float deltaSeconds) {

        bool firstClip = _elapsed < _settings.ChargeClipSeconds;
        _elapsed += deltaSeconds;
        if (firstClip && _elapsed >= _settings.ChargeClipSeconds) {

            owner.Animator.Play(new AnimationPlayback() { Clip = _settings.ChargeLoopClip, Restart = true, Loop = true, Speed = 1.0f });

        }

        float ratio = Math.Clamp(_elapsed / _settings.ChargeSeconds, 0.0f, 1.0f);
        float ease = ratio * ratio * (3.0f - 2.0f * ratio);
        owner.Motor.Teleport(_start + Vector3.UnitY * (_settings.ChargeRise * MathF.Min(ease * 3.0f, 1.0f)));
        float top = owner.Health.Maximum;
        // 区切りより下へは減らないので、回復の間の攻撃は回復を遅らせるだけになる。
        owner.Health.Set(MathF.Max(owner.Health.Current, float.Lerp(_healFrom, top, ease)));
        FollowEffects(owner);
        if (ratio < 1.0f) {

            return;

        }

        owner.Health.Set(top);
        if (_elapsed < _settings.ChargeClipSeconds) {

            owner.Animator.Play(new AnimationPlayback() { Clip = _settings.ChargeLoopClip, Restart = true, Loop = true, Speed = 1.0f });

        }

        SetSound(owner, _settings.HealSound, false);
        SetSound(owner, _settings.ChargeSound, true);
        _step = Step.Charge;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// その場で光を溜め続け、左右のトリガーの同時押しの案内を出す。押されたら覚醒の台本へ進む。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数</param>
    private void TickCharge(BossController owner, float deltaSeconds) {

        _elapsed += deltaSeconds;
        owner.Motor.Teleport(_start + Vector3.UnitY * _settings.ChargeRise);
        FollowEffects(owner);
        SetSound(owner, _settings.ChargeSound, true);
        owner.ActionPrompt = Prompt(owner);
        if (_god.Blade.ReadPressed() && owner.Player.IsAlive) {

            owner.ActionPrompt = null;
            BeginAwaken(owner);
            return;

        }

        // 猶予を過ぎたら光球を投げ下ろす。投げたらもう案内を出さず、押しても覚醒しない。
        if (_elapsed >= _settings.LimitSeconds) {

            owner.ActionPrompt = null;
            BeginRelease(owner);

        }

    }
    /// <summary>
    /// 光球を投げ下ろす台本を進める。地面へ着弾した合図でプレイヤーを倒し、Diedまでの移り変わりを白→黒・戦闘を止める形にする。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickRelease(BossController owner) {

        if (_cinematic is not { } cinematic) {

            return;

        }

        cinematic.Tick(owner.RealDelta);
        if (cinematic.Passed(_settings.ImpactMarker) && owner.Player.IsAlive) {

            PlayerController player = owner.Player;
            player.DeathPresentation = _settings.Death;
            player.ExternallyInvulnerable = false;
            player.Kill();

        }

    }
    /// <summary>
    /// 覚醒の台本を進める。合図で覚醒させ、光の刃の合図で止めて案内を出し、押されたら一閃して続ける。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void TickAwaken(BossController owner) {

        if (_cinematic is not { } cinematic) {

            return;

        }

        if (_waitingBlade) {

            owner.ActionPrompt = Prompt(owner);
            if (!_god.Blade.ReadPressed()) {

                return;

            }

            owner.ActionPrompt = null;
            _waitingBlade = false;
            _god.Blade.Begin(scripted: true);

        }

        cinematic.Tick(owner.RealDelta);
        if (cinematic.Passed(_settings.AwakenMarker)) {

            _god.AwakenPlayer();

        }

        if (cinematic.Passed(GaugeFullMarker)) {

            _god.Blade.Fill();

        }

        if (cinematic.Passed(_settings.BladePromptMarker)) {

            _waitingBlade = true;

        }

        _god.Blade.AdvanceScriptedStrike(cinematic.Passed("bladeSwing"), cinematic.Passed("bladeHit"));
        if (cinematic.Passed(_settings.CancelMarker)) {

            StopEffects();

        }

        if (cinematic.Finished) {

            _god.Blade.End();
            EndCinematic(owner);
            owner.ClearEncounterEffects();
            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);

        }

    }
    /// <summary>
    /// 光の刃の案内を、画面の中央より少し下へ出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>案内</returns>
    private BossActionPrompt Prompt(BossController owner) => new(new Vector2(0.0f, -180.0f), _god.GameInput.SelectedGamepad is { Connected: true },
        AwakenBlade.Label(_god.GameInput));
    /// <summary>
    /// プレイヤーの操作と被弾を止め、覚醒の台本を戦闘広場の中央の座標系で始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginAwaken(BossController owner) {

        SetSound(owner, _settings.ChargeSound, false);

        owner.ScriptedInvulnerable = true;
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = true;

        }

        PlayerController player = owner.Player;
        player.SetControlLocked(true);
        player.SetCinematicPose(true);
        player.ExternallyInvulnerable = true;
        BossCinematicFooting.Settle(owner, _god.ArenaCenter);
        _cinematic = new BossCinematicPlayer(owner, _awaken);
        _cinematic.Begin(_god.ArenaForward, _god.ArenaCenter);
        _step = Step.Awaken;

    }
    /// <summary>
    /// 溜めた光球を投げ下ろす台本を始める。頭上の光球は台本の中で投げる光球に置き換え、プレイヤーの操作を止める（被弾は止めない）。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void BeginRelease(BossController owner) {

        SetSound(owner, _settings.ChargeSound, false);

        _orb?.Stop();
        _orb = null;
        owner.Player.SetControlLocked(true);
        _cinematic = new BossCinematicPlayer(owner, _release);
        _cinematic.Begin(_god.ArenaForward, _god.ArenaCenter);
        _step = Step.Release;

    }
    /// <summary>
    /// 覚醒の台本を止めて、借りていた操作・被弾・ロックオンを戻す。二度呼んでも一度だけ戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void EndCinematic(BossController owner) {

        if (_cinematic is null) {

            return;

        }

        _cinematic.Dispose();
        _cinematic = null;
        _waitingBlade = false;
        owner.ScriptedInvulnerable = false;
        PlayerController player = owner.Player;
        player.SetCinematicPose(false);
        player.SetExpressionOverride(null);
        player.ExternallyInvulnerable = false;
        player.SetControlLocked(false);
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = false;

        }

        owner.ReleaseCameraDirector();

    }
    /// <summary>
    /// 光を体と頭上へ追従させる。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void FollowEffects(BossController owner) {

        _charge?.SetPosition(owner.AimPoint);
        _orb?.SetPosition(OrbPoint(owner));

    }
    /// <summary>
    /// 回復・入力待ちの音を、演出の段階に合わせて開始または停止する。
    /// </summary>
    /// <param name="owner">音の再生先を持つボス</param>
    /// <param name="cue">音の識別子。空なら再生しない</param>
    /// <param name="active">再生を維持するか</param>
    private void SetSound(BossController owner, string cue, bool active) {

        if (cue.Length > 0) {

            owner.Sounds?.SetOwned(cue, this, active, OrbPoint(owner));

        }

    }
    /// <summary>
    /// 溜めのエフェクトを止める。
    /// </summary>
    private void StopEffects() {

        _charge?.Stop();
        _charge = null;
        _orb?.Stop();
        _orb = null;

    }
    /// <summary>
    /// 頭上の光球の位置を求める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>頭上の位置</returns>
    private Vector3 OrbPoint(BossController owner) => owner.Position + Vector3.UnitY * _settings.OrbHeight;

    /// <summary>
    /// ピンチの段階。
    /// </summary>
    private enum Step {

        // 瞬間移動で中央へ戻る
        Return,
        // 戦闘のまま光を取り込んで回復する
        Heal,
        // 回復し終えて光を溜め、プレイヤーの覚醒を待つ
        Charge,
        // プレイヤーが覚醒し、光の刃で溜めを斬り裂く
        Awaken,
        // 覚醒が間に合わず、光球を投げ下ろしてプレイヤーを倒す
        Release

    }

}
