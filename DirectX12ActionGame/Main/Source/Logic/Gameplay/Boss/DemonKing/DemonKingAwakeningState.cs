using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第1形態の2本目のHPを削り切った後の覚醒。魔王が倒れ、プレイヤーが勝利の構えを始めた所で異変が起き、
/// 光の柱が天井を突き破って第2形態（God）へ交代する。勝利と記録はここでは確定しない。
/// Godの準備ができてから王のHPを0にして非表示にし、戦闘の勝敗はGodで決める。
/// </summary>
internal sealed class DemonKingAwakeningState : IBossState {

    /// <summary>
    /// 状態を所有する王を保持する。
    /// </summary>
    private readonly DemonKingBossController _king;
    /// <summary>
    /// 倒れる場面の台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _fall;
    /// <summary>
    /// 覚醒の場面の台本を保持する。
    /// </summary>
    private readonly BossCinematicScript _awaken;
    /// <summary>
    /// 勝利の構えのTimelineを保持する。
    /// </summary>
    private readonly PlayerVictoryTimeline _victoryTimeline;
    /// <summary>
    /// 偽の勝利でピースを見せた瞬間に鳴らす効果音を保持する。
    /// </summary>
    private readonly string _peaceSound;
    /// <summary>
    /// 勝利の構えがピースに届いてから覚醒の異変を始めるまでの秒数を保持する。
    /// </summary>
    private readonly float _afterPeaceSeconds;
    /// <summary>
    /// 天井と周りを破壊後へ差し替える合図の名前を保持する。
    /// </summary>
    private readonly string _swapMarker;
    /// <summary>
    /// 差し替えで消す物（通常の天井と周り）を保持する。
    /// </summary>
    private readonly GameObject[] _hide;
    /// <summary>
    /// 差し替えで出す物（破壊後の天井・浮石など）を保持する。
    /// </summary>
    private readonly GameObject[] _show;
    /// <summary>
    /// 交代する第2形態のGameObjectを保持する。
    /// </summary>
    private readonly GameObject _successor;

    /// <summary>
    /// 現在の段階を保持する。
    /// </summary>
    private Step _step;
    /// <summary>
    /// 再生中の台本を保持する。
    /// </summary>
    private BossCinematicPlayer? _cinematic;
    /// <summary>
    /// 覚醒で床の紋章を光でなぞる演出を保持する。無ければnull。
    /// </summary>
    private readonly FloorTrace? _trace;
    /// <summary>
    /// 勝利の構えを保持する。
    /// </summary>
    private PlayerVictorySequence? _victory;
    /// <summary>
    /// 現在の段階の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 台本の座標系の原点（戦闘広場の魔法陣の中央）を保持する。
    /// </summary>
    private Vector3 _origin;
    /// <summary>
    /// 台本の座標系の正面（大扉の方）を保持する。
    /// </summary>
    private Vector3 _forward = Vector3.UnitZ;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    public string DisplayName => _step switch { Step.Fall => "Fall", Step.Victory => "FalseVictory", Step.Awaken => "Awaken", _ => "Handoff" };
    /// <summary>
    /// 覚醒の間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 覚醒の間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 覚醒の間は段階の気を消す。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;
    /// <summary>
    /// 演出の間は戦闘時間へ含めない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>常にfalse</returns>
    public bool CountsBattleTime(BossController owner) => false;

    /// <summary>
    /// 第2形態へ交代し終えたかを取得する。
    /// </summary>
    internal bool HandedOff => _step == Step.Done;

    /// <summary>
    /// 台本・勝利の構え・差し替える物・交代先を受け取る。
    /// </summary>
    /// <param name="king">状態を所有する王</param>
    /// <param name="settings">覚醒の設定</param>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="hide">差し替えで消す物</param>
    /// <param name="show">差し替えで出す物</param>
    /// <param name="successor">交代する第2形態</param>
    /// <param name="trace">床の紋章をなぞる演出。無ければnull</param>
    internal DemonKingAwakeningState(DemonKingBossController king, DemonKingAwakeningSettings settings, AssetManager assets,
        GameObject[] hide, GameObject[] show, GameObject successor, FloorTrace? trace) {

        _king = king;
        _fall = BossCinematicScript.Load(assets, settings.FallScript);
        _awaken = BossCinematicScript.Load(assets, settings.AwakenScript);
        _victoryTimeline = PlayerVictoryTimeline.Load(assets, settings.VictoryTimeline);
        _peaceSound = settings.PeaceSound;
        _afterPeaceSeconds = settings.AfterPeaceSeconds;
        _swapMarker = settings.SwapMarker;
        _hide = hide;
        _show = show;
        _successor = successor;
        _trace = trace;
        SettingsValidation.Require(_awaken.MarkerTime(_swapMarker) is not null, settings.AwakenScript, $"合図{_swapMarker}がありません。");

    }

    /// <summary>
    /// 攻撃と判定を止め、プレイヤーの操作と被弾を止めて倒れる台本を始める。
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
        // 吹き飛ばされた魔王が魔法陣の中央に倒れるよう、台本は戦闘広場の中央を原点にする。
        _origin = _king.ArenaCenter;
        _forward = _king.ArenaForward;
        Begin(owner, _fall);
        _step = Step.Fall;
        _elapsed = 0.0f;

    }
    /// <summary>
    /// 倒れる・勝利の構え・覚醒・交代の順に進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">ボスの時間倍率を掛けた秒数（演出は実時間で進める）</param>
    public void Tick(BossController owner, float deltaSeconds) {

        float delta = owner.RealDelta;
        _elapsed += delta;
        switch (_step) {

            case Step.Fall:
                _cinematic?.Tick(delta);
                if (_cinematic is { Finished: true }) {

                    EndCinematic();
                    // 倒れた王を背に、プレイヤーが勝利の構えを始める。ピースの後で異変が始まる。
                    owner.Player.SetControlLocked(false);
                    _victory = new PlayerVictorySequence(owner.Player, owner.CameraRig, _victoryTimeline);
                    _victory.Start();
                    _step = Step.Victory;
                    _elapsed = 0.0f;

                }

                break;

            case Step.Victory:
                // 勝利の構えも、倒れる場面から覚醒へ続く一連の演出として飛ばせる。
                owner.CinematicSkip.Offer();
                bool wasPeaceShown = _victory?.PeaceShown == true;
                _victory?.Tick(delta);
                // ピースまで見せ、少し間を置いてから床の魔法陣がなぞられ始める。
                if (_victory is { PeaceShown: true } && !wasPeaceShown) {

                    owner.Sounds?.Play(_peaceSound);
                    _elapsed = 0.0f;

                }
                else if (_victory is { PeaceShown: false }) {

                    _elapsed = 0.0f;

                }
                else if (_elapsed >= _afterPeaceSeconds) {

                    _victory?.Dispose();
                    _victory = null;
                    owner.Player.SetControlLocked(true);
                    owner.Player.SetCinematicPose(true);
                    // 第2形態を姿を消したまま先に出し、覚醒の場面の間にモデルを準備させる。
                    _successor.Active = true;
                    Begin(owner, _awaken);
                    _trace?.Play();
                    _step = Step.Awaken;
                    _elapsed = 0.0f;

                }

                break;

            case Step.Awaken:
                _cinematic?.Tick(delta);
                if (_cinematic?.Passed(_swapMarker) == true) {

                    Swap();

                }

                if (_cinematic is { Finished: true }) {

                    EndCinematic();
                    HandOff(owner);

                }

                break;

            case Step.Handoff:
                // 交代先が開始して状態へ入ってから王を倒す。先に倒すと、敵が全員倒れた扱いで勝利になる。
                if (_successor.GetComponent<BossController>() is { IsRuntimeReady: true, CurrentState: not null and not DemonGateState }) {

                    _step = Step.Done;
                    owner.Health.Set(0.0f);
                    owner.GameObject.Active = false;

                }

                break;

        }

    }
    /// <summary>
    /// 途中で抜ける時は、台本と勝利の構えを止めてプレイヤーを戻す。交代し終えた後は交代先の演出が操作を持つので何もしない。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        EndCinematic();
        _victory?.Dispose();
        _victory = null;
        if (_step is Step.Done or Step.Handoff) {

            return;

        }

        ReleasePlayer(owner);

    }

    /// <summary>
    /// 台本を戦闘広場の中央の座標系で始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="script">再生する台本</param>
    private void Begin(BossController owner, BossCinematicScript script) {

        EndCinematic();
        _cinematic = new BossCinematicPlayer(owner, script);
        _cinematic.Begin(_forward, _origin);

    }
    /// <summary>
    /// 再生中の台本を止める。
    /// </summary>
    private void EndCinematic() {

        _cinematic?.Dispose();
        _cinematic = null;

    }
    /// <summary>
    /// 天井と周りを破壊後の版へ差し替え、浮石を出す。
    /// </summary>
    private void Swap() {

        foreach (GameObject item in _hide) {

            item.Active = false;

        }

        foreach (GameObject item in _show) {

            item.Active = true;

        }

    }
    /// <summary>
    /// 光の中で王を消し、第2形態を出す。プレイヤーの操作は交代先の登場が受け取る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void HandOff(BossController owner) {

        Swap();
        owner.SetBodyRendering(false);
        if (owner.GameObject.GetComponent<CharacterAdornments>() is { } adornments) {

            adornments.Enabled = false;

        }

        // 操作と被弾は止めたまま、第2形態の登場の台本へ渡す（登場の終わりに戻る）。押し合いと姿勢だけ先に戻す。
        owner.ScriptedInvulnerable = false;
        PlayerController player = owner.Player;
        player.BodySeparationEnabled = true;
        owner.BodySeparationEnabled = true;
        player.SetCinematicPose(false);
        player.SetExpressionOverride(null);
        _successor.GetComponent<DemonGodIntro>()?.Release();
        _step = Step.Handoff;

    }
    /// <summary>
    /// プレイヤーの操作と被弾、押し合いを戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    private static void ReleasePlayer(BossController owner) {

        owner.ScriptedInvulnerable = false;
        PlayerController player = owner.Player;
        player.BodySeparationEnabled = true;
        owner.BodySeparationEnabled = true;
        player.SetCinematicPose(false);
        player.SetExpressionOverride(null);
        player.ExternallyInvulnerable = false;
        player.SetControlLocked(false);

    }

    /// <summary>
    /// 覚醒の段階。
    /// </summary>
    private enum Step {

        // 王が倒れる
        Fall,
        // プレイヤーが勝利の構えを始める
        Victory,
        // 王が覚醒し、光の柱が天井を突き破る
        Awaken,
        // 第2形態の準備を待つ
        Handoff,
        // 交代し終えた
        Done

    }

}
