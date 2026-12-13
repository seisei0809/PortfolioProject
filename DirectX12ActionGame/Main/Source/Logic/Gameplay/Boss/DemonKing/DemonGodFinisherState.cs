using System.Numerics;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態の撃破。押し返した光で吹き飛んだ魔王の胸を、覚醒したプレイヤーの最後の一撃が貫く。
/// 魔王は宙で止まってうなだれ、届かない手をプレイヤーへ伸ばし、天を仰いで光になって消える。台本の後は共通の勝利の構えへつなぐ。
/// </summary>
internal sealed class DemonGodFinisherState : IBossState {

    /// <summary>
    /// 状態を所有する第2形態を保持する。
    /// </summary>
    private readonly DemonGodBossController _god;
    /// <summary>
    /// 結末の台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _script;
    /// <summary>
    /// 勝利の構えのTimelineを保持する。
    /// </summary>
    private readonly PlayerVictoryTimeline _victoryTimeline;
    /// <summary>
    /// 体を消す（光になりきる）合図の名前を保持する。
    /// </summary>
    private readonly string _vanishMarker;

    /// <summary>
    /// 頭から消えていく描き消しを始める合図の名前を保持する。
    /// </summary>
    private readonly string _dissolveMarker;
    /// <summary>
    /// 光輪が砕けて飾りを外す合図の名前を保持する。
    /// </summary>
    private readonly string _haloMarker;
    /// <summary>
    /// 最後の一閃の前に入力を待つ合図の名前を保持する。
    /// </summary>
    private readonly string _finalPromptMarker;
    /// <summary>
    /// 頭から足元まで消えきる秒数を保持する。
    /// </summary>
    private readonly float _dissolveSeconds;
    /// <summary>
    /// 境目に沿って動かす白い粒子のエフェクトのPathを保持する。
    /// </summary>
    private readonly string _dissolveEffect;
    /// <summary>
    /// 体へ掛ける描き消しを保持する（空中神殿の登場の描き出しを逆に進める）。
    /// </summary>
    private readonly WarpForming _forming;

    /// <summary>
    /// 再生中の台本を保持する。
    /// </summary>
    private BossCinematicPlayer? _cinematic;
    /// <summary>
    /// 描き消しを始めた台本の時刻を保持する。まだなら負。
    /// </summary>
    private float _dissolveAt = -1.0f;
    /// <summary>
    /// 境目の白い粒子を保持する。
    /// </summary>
    private EffekseerInstance? _band;
    /// <summary>
    /// 勝利の構えを保持する。
    /// </summary>
    private PlayerVictorySequence? _victory;
    /// <summary>
    /// 構えたまま最後の一閃の入力を待っているかを保持する。
    /// </summary>
    private bool _waitingFinal;
    /// <summary>
    /// 最後の一閃の入力を待つ間、プレイヤーを留める位置（Motorの位置）を保持する。待つ間は台本が進まないので、重力で落ちないよう毎Frame置き直す。
    /// </summary>
    private Vector3 _holdPosition;
    /// <summary>
    /// 最後の一閃の入力を待つ間、神を留める位置（Motorの位置）を保持する。待つ間は台本が進まないので、落ちないよう毎Frame置き直す。
    /// </summary>
    private Vector3 _holdBossPosition;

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
    /// 勝利の構えへ進んだかを取得する。
    /// </summary>
    internal bool Victory => _victory is not null;

    /// <summary>
    /// 設定を受け取り、台本と勝利のTimelineを読む。
    /// </summary>
    /// <param name="god">状態を所有する第2形態</param>
    /// <param name="settings">撃破の設定</param>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="forming">体へ掛ける描き消し</param>
    internal DemonGodFinisherState(DemonGodBossController god, DemonGodFinisherSettings settings, AssetManager assets, WarpForming forming) {

        _god = god;
        _script = BossCinematicScript.Load(assets, settings.Script);
        _victoryTimeline = PlayerVictoryTimeline.Load(assets, settings.VictoryTimeline);
        _vanishMarker = settings.VanishMarker;
        _dissolveMarker = settings.DissolveMarker;
        _haloMarker = settings.HaloMarker;
        _finalPromptMarker = settings.FinalPromptMarker;
        _dissolveSeconds = settings.DissolveSeconds;
        _dissolveEffect = settings.DissolveEffect;
        _forming = forming;
        SettingsValidation.Require(_script.MarkerTime(_dissolveMarker) is not null, settings.Script, $"合図{_dissolveMarker}がありません。");
        SettingsValidation.Require(_script.MarkerTime(_vanishMarker) is not null, settings.Script, $"合図{_vanishMarker}がありません。");
        SettingsValidation.Require(_script.MarkerTime(_haloMarker) is not null, settings.Script, $"合図{_haloMarker}がありません。");
        SettingsValidation.Require(_script.MarkerTime(_finalPromptMarker) is not null, settings.Script, $"合図{_finalPromptMarker}がありません。");

    }

    /// <summary>
    /// 攻撃と判定を止め、プレイヤーの操作と被弾を止めて結末の台本を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ScriptedInvulnerable = true;
        owner.ActionPrompt = null;
        owner.Timeline.Stop();
        owner.Strikes.Clear();
        owner.Projectiles.Clear();
        owner.ClearEncounterEffects();
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } self) {

            self.Suspended = true;

        }

        PlayerController player = owner.Player;
        player.SetControlLocked(true);
        player.SetCinematicPose(true);
        player.ExternallyInvulnerable = true;
        player.BodySeparationEnabled = false;
        owner.BodySeparationEnabled = false;
        BossCinematicFooting.Settle(owner, _god.ArenaCenter);
        // 魔王もプレイヤーも戦闘広場の中央付近へ置き直してから見せる。
        _dissolveAt = -1.0f;
        _waitingFinal = false;
        _cinematic = new BossCinematicPlayer(owner, _script);
        _cinematic.Begin(_god.ArenaForward, _god.ArenaCenter);

    }
    /// <summary>
    /// 台本を進め、終わったら勝利の構えへつなぐ。ピースを見せたらHPを0にして勝利を確定させる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数（演出は実時間で進める）</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (_cinematic is { } cinematic) {

            // 無数に斬った後は構えたまま止め、覚醒と同じ操作で最後の一閃を出させる。
            if (_waitingFinal) {

                owner.ActionPrompt = new BossActionPrompt(new Vector2(0.0f, -180.0f), _god.GameInput.SelectedGamepad is { Connected: true },
                    AwakenBlade.Label(_god.GameInput));
                owner.Player.Motor.Teleport(_holdPosition);
                owner.Motor.Teleport(_holdBossPosition);
                if (!_god.Blade.ReadPressed()) {

                    return;

                }

                owner.ActionPrompt = null;
                _waitingFinal = false;

            }

            cinematic.Tick(owner.RealDelta);
            if (cinematic.Passed(_finalPromptMarker)) {

                _waitingFinal = true;
                _holdPosition = owner.Player.Motor.Position;
                _holdBossPosition = owner.Motor.Position;
                // 押す前の入力を残さないよう、ここで一度読み捨てる。
                _god.Blade.ReadPressed();

            }
            // 連続斬りの間だけ、プレイヤーの手から光の刃を伸ばす。
            if (cinematic.Passed("bladeOn")) {

                _god.Blade.ShowBlade();

            }

            if (cinematic.Passed("bladeOff")) {

                _god.Blade.HideBlade();

            }

            if (cinematic.Passed(_haloMarker) && owner.GameObject.GetComponent<CharacterAdornments>() is { } adornments) {

                // 光輪が砕ける瞬間に、背中の光輪と頭の魂などの飾りを外す。砕ける光は台本のエフェクトが出す。
                adornments.Enabled = false;

            }

            if (cinematic.Passed(_dissolveMarker)) {

                _dissolveAt = cinematic.Time;
                _forming.Begin(owner.Position);
                _band = owner.Effects.Spawn(_dissolveEffect, owner.AimPoint);

            }

            TickDissolve(owner, cinematic);
            if (cinematic.Passed(_vanishMarker)) {

                EndDissolve(owner);
                owner.SetBodyRendering(false);

            }

            if (cinematic.Finished) {

                cinematic.Dispose();
                _cinematic = null;
                owner.Player.Motor.SuspendGravity = false;
                owner.Player.SetCinematicPose(false);
                _victory = new PlayerVictorySequence(owner.Player, owner.CameraRig, _victoryTimeline);
                _victory.Start(approach: true);

            }

            return;

        }

        _victory?.Tick(owner.RealDelta);
        if (_victory is { PeaceShown: true } && owner.IsAlive) {

            owner.Health.Set(0);

        }

    }
    /// <summary>
    /// 台本と勝利の構えを止め、プレイヤーの操作などを戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        EndDissolve(owner);
        _cinematic?.Dispose();
        _cinematic = null;
        _victory?.Dispose();
        _victory = null;
        owner.ScriptedInvulnerable = false;
        owner.ActionPrompt = null;
        _waitingFinal = false;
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
    /// 頭から足元へ境目を下げ、境目の高さへ白い粒子を運ぶ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="cinematic">再生中の台本</param>
    private void TickDissolve(BossController owner, BossCinematicPlayer cinematic) {

        if (_dissolveAt < 0.0f) {

            return;

        }

        float progress = 1.0f - Math.Clamp((cinematic.Time - _dissolveAt) / _dissolveSeconds, 0.0f, 1.0f);
        Vector3 feet = owner.Position;
        _forming.Update(progress, feet, cinematic.Time);
        float front = feet.Y + _forming.Height * progress;
        owner.Effects.Move(_band, new Vector3(feet.X, front, feet.Z));

    }
    /// <summary>
    /// 描き消しのMaterialと境目の粒子を外す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void EndDissolve(BossController owner) {

        if (_dissolveAt < 0.0f) {

            return;

        }

        _dissolveAt = -1.0f;
        _forming.End();
        owner.Effects.Stop(_band);
        _band = null;

    }

}
