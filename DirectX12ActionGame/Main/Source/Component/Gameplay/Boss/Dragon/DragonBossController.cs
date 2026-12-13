using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通のボス戦闘へドラゴンの移動・撃墜・演出を接続し、専用設定と実行部品を所有する。
/// </summary>
[SceneComponent("DragonBossController")]
public sealed class DragonBossController : BossController {

    /// <summary>
    /// Sceneで選ぶ、飛び方の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string flight = string.Empty;
    /// <summary>
    /// Sceneで選ぶ、Break（撃墜・転倒）の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string down = string.Empty;
    /// <summary>
    /// Sceneで選ぶ、床の上での小さな怯みのTimelineのPathを保持する。
    /// </summary>
    [SerializeField]
    private string groundHitReact = string.Empty;

    /// <summary>
    /// 着地可能な床をSceneから渡すチェッカーの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? landingChecker = null;

    /// <summary>
    /// 読み込んだ飛び方の設定を保持する。
    /// </summary>
    private DragonFlightSettings _flight = new();
    /// <summary>
    /// 読み込んだBreakの設定を保持する。
    /// </summary>
    private DragonDownSettings _down = new();
    /// <summary>
    /// QTEの連打を読む部品を保持する。開始時に作る。
    /// </summary>
    private BossInputReader? _clashInputReader;
    /// <summary>
    /// 中央の隕石と残留マグマを保持する。攻撃Stateが変わっても所有を続ける。
    /// </summary>
    private DragonCalderaField? _caldera;

    /// <summary>
    /// 共通の移動口と同じ個体を、専用の型で参照する。開始時に一度だけ生成する。
    /// </summary>
    private DragonFlightLocomotion? _flightLocomotion;

    /// <summary>
    /// Sceneから渡された着地点チェッカーを取得する。
    /// </summary>
    internal BossLandingChecker LandingChecker => landingChecker.RequireComponent<BossLandingChecker>("DragonBossController.landingCheckerに着地点チェッカーを指定してください。");
    /// <summary>
    /// ステージの床と回廊の配置を取得する。
    /// </summary>
    internal DragonLaneSettings Lanes => _flight.Lanes;
    /// <summary>
    /// 飛び方の設定を取得する。
    /// </summary>
    internal DragonFlightSettings Flight => _flight;
    /// <summary>
    /// 開始時に生成した飛行の実行部品を取得する。
    /// </summary>
    internal DragonFlightLocomotion FlightLocomotion => _flightLocomotion ?? throw new InvalidOperationException("ドラゴンの移動は開始されていません。");
    /// <summary>
    /// 移動と攻撃が共有する床の接続を取得する。
    /// </summary>
    internal DragonFooting Footing => FlightLocomotion.Footing;
    /// <summary>
    /// 中央の隕石攻撃を所有する部品を取得する。
    /// </summary>
    internal DragonCalderaField Caldera => _caldera ?? throw new InvalidOperationException("中央の隕石攻撃が設定されていません。");
    /// <summary>
    /// QTEの連打を読む部品を取得する。
    /// </summary>
    internal BossInputReader ClashInputReader => _clashInputReader ?? throw new InvalidOperationException("DragonBossControllerは開始されていません。");
    /// <summary>
    /// 床の上（地上・回廊）にいる時は地上の被弾のTimeline、空中ではProfileのhitReactを取得する。
    /// </summary>
    internal override string HitReactTimeline => Footing.OnFloor ? groundHitReact : base.HitReactTimeline;

    /// <summary>
    /// ドラゴンだけの攻撃の種類を、Profileを読む前に登録する。
    /// </summary>
    static DragonBossController() => DragonAttacks.EnsureRegistered();
    /// <summary>
    /// ボス本体を進め、攻撃Stateから独立した中央の危険地帯を更新する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    public override void Update(float deltaSeconds) {

        base.Update(deltaSeconds);
        if (!Context.SimulationPaused) {

            _caldera?.Tick(deltaSeconds);

        }

    }
    /// <summary>
    /// 所有している危険地帯を先に解放してからボスを破棄する。
    /// </summary>
    public override void OnDestroy() {

        _caldera?.Dispose();
        base.OnDestroy();

    }
    /// <summary>
    /// Sceneで指定した飛び方の設定を読む。
    /// </summary>
    /// <param name="profile">読み込んだProfile</param>
    protected override void LoadBossSettings(BossProfile profile) {

        _flight = DragonFlightSettings.Load(Assets, flight);
        _down = DragonDownSettings.Load(Assets, down);
        foreach (string id in _flight.RingExcludedAttacks) {

            SettingsValidation.Require(profile.Attacks.Any(attack => attack.Id == id), "DragonBossController.flight.ringExcludedAttacks",
                $"回廊で除く攻撃IDが見つかりません: {id}");

        }
        foreach (BossAttackSettings attack in profile.Attacks) {

            if (attack.Stance is "ground" or "perch" && attack.MinStartAngle == 0.0f) {

                SettingsValidation.Require(attack.MaxStartAngle >= _flight.Landing.TurnTolerance,
                    "DragonBossController.attacks." + attack.Id + ".maxStartAngle",
                    "足踏みせず攻撃できる角度差（landing.turnTolerance）以上を指定してください。");

            }

        }
        SettingsValidation.Text(groundHitReact, "DragonBossController.groundHitReact");

    }
    /// <summary>
    /// QTEの入力と、中央の隕石・残留マグマを所有する部品を用意する。
    /// </summary>
    protected override void OnBossStarted() {

        InputActionMap map = Input.GetActionMap("Player");
        _clashInputReader = new BossInputReader(map.GetAction("Attack"), map.GetAction("HeavyAttack"), Core, Input);

    }
    /// <summary>
    /// 中央の隕石と残留マグマを、攻撃をまたいで所有する場として用意する。中央の大技の攻撃の登録から呼ばれる。
    /// </summary>
    /// <param name="settings">中央の大技の設定</param>
    internal void PrepareCaldera(DragonCalderaSettings settings) {

        _caldera?.Dispose();
        _caldera = new DragonCalderaField(this, settings);

    }
    /// <summary>
    /// 状態をまたいで残る攻撃の予告・効果・音を解除する。
    /// </summary>
    internal void StopPersistentAttacks() => _caldera?.Dispose();
    /// <summary>
    /// 再戦時に中央の危険地帯を初期化する。
    /// </summary>
    protected override void OnBossReset() => StopPersistentAttacks();
    /// <summary>
    /// 無効化したボスが効果や予告を残さないようにする。
    /// </summary>
    /// <param name="active">有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _caldera?.Dispose();

        }

    }
    /// <summary>
    /// 攻撃の間の動き方を、ホバーと回廊の周回を繰り返す飛び方にする。
    /// </summary>
    /// <returns>ドラゴンの飛び方</returns>
    private protected override BossLocomotion CreateLocomotion() => _flightLocomotion = new DragonFlightLocomotion(this, _flight, new Random());
    /// <summary>
    /// Breakを、空中なら床へ墜ちる・床の上なら倒れる状態にする。
    /// </summary>
    /// <returns>ドラゴンのBreakの状態</returns>
    private protected override IBossState CreateBreakState() => new DragonDownState(this, _down);

}
