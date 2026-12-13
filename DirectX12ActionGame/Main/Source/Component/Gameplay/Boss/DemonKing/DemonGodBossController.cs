using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王の第2形態（God）。床に足をつけずに浮いたまま戦う。共通のボス戦闘へ、QTEの入力と、
/// ピンチの裁きの後に覚醒したプレイヤーから受けるダメージの増加と、プレイヤーの覚醒のオーラを接続する。
/// </summary>
[SceneComponent("DemonGodBossController")]
public sealed class DemonGodBossController : BossController {

    /// <summary>
    /// 戦闘広場の中央の足元（World）を保持する。演出の座標系の原点に使う。
    /// </summary>
    [SerializeField]
    private GameObject? arenaFrame = null;
    /// <summary>
    /// プレイヤーが覚醒した後に、このボスが受けるダメージの倍率を保持する。
    /// </summary>
    [SerializeField]
    private float awakenedDamageMultiplier = 2.5f;
    /// <summary>
    /// 覚醒した後の戦闘中に、プレイヤーのHPが1秒ごとに戻る量を保持する。
    /// </summary>
    [SerializeField]
    private float awakenedRegenPerSecond = 0.0f;
    /// <summary>
    /// 覚醒したプレイヤーの体を包むオーラの粒子のPathを保持する。{Element}は属性名に置き換える。
    /// </summary>
    [SerializeField]
    private string awakenedAura = string.Empty;
    /// <summary>
    /// 覚醒したプレイヤーの光の刃の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string awakenBlade = string.Empty;
    /// <summary>
    /// 瞬間移動の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string warp = string.Empty;

    /// <summary>
    /// QTEと操作の案内の入力を読む部品を保持する。
    /// </summary>
    private BossInputReader? _inputReader;
    /// <summary>
    /// 覚醒したプレイヤーのオーラを保持する。
    /// </summary>
    private NativeParticleEffect? _aura;
    /// <summary>
    /// 覚醒したプレイヤーの光の刃を保持する。
    /// </summary>
    private AwakenBlade? _blade;
    /// <summary>
    /// 瞬間移動を保持する。
    /// </summary>
    private DemonGodWarp? _warp;

    /// <summary>
    /// 戦闘広場の中央の足元を取得する。
    /// </summary>
    internal Vector3 ArenaCenter => ArenaFrame.Transform.GetPosition();
    /// <summary>
    /// 床へ置く判定の高さを、戦闘広場の床の高さにする。
    /// </summary>
    internal override float? StrikeFloorHeight => ArenaCenter.Y;
    /// <summary>
    /// 演出の座標系の正面を取得する。
    /// </summary>
    internal Vector3 ArenaForward => GameMath.DirectionFromYaw(ArenaFrame.Transform.Rotation[1]);
    /// <summary>
    /// QTEと操作の案内の入力を読む部品を取得する。
    /// </summary>
    internal BossInputReader InputReader => _inputReader ?? throw new InvalidOperationException("DemonGodBossControllerは開始されていません。");
    /// <summary>
    /// プレイヤーが覚醒したかを取得する。
    /// </summary>
    internal bool PlayerAwakened { get; private set; }
    /// <summary>
    /// 覚醒の台本で、最初の一閃の入力を待っているかを取得する。
    /// </summary>
    internal bool WaitingForFirstBlade => CurrentState is DemonGodJudgmentState { WaitingForFirstBlade: true };
    /// <summary>
    /// 覚醒の台本が表示するゲージ量を取得する。表示しない時はnullを返す。
    /// </summary>
    internal float? FirstBladeGauge => (CurrentState as DemonGodJudgmentState)?.FirstBladeGauge;
    /// <summary>
    /// 覚醒したプレイヤーの光の刃を取得する。
    /// </summary>
    internal Input GameInput => Input;
    /// <summary>
    /// 瞬間移動を取得する。
    /// </summary>
    internal DemonGodWarp Warp => _warp ?? throw new InvalidOperationException("DemonGodBossControllerは開始されていません。");
    /// <summary>
    /// 覚醒したプレイヤーの光の刃を取得する。
    /// </summary>
    internal AwakenBlade Blade => _blade ?? throw new InvalidOperationException("DemonGodBossControllerは開始されていません。");
    /// <summary>
    /// 戦闘中に光の刃を振れる状態か取得する（覚醒済み・ゲージ満タン・操作できる戦闘中）。
    /// </summary>
    internal bool BladeAvailable => PlayerAwakened && _blade is { Ready: true } && IsAlive && CurrentState is BossIdleState or BossAttackState;

    /// <summary>
    /// Sceneで指定された戦闘広場の基準を取得する。
    /// </summary>
    private GameObject ArenaFrame => arenaFrame ?? throw new InvalidOperationException("戦闘広場の基準がありません。");

    /// <summary>
    /// 設定値を検証してから共通の部品を組み立てる。
    /// </summary>
    public override void Start() {

        SettingsValidation.NotNull(arenaFrame, "DemonGodBossController.arenaFrame", "戦闘広場の基準を指定してください。");
        SettingsValidation.Number(awakenedDamageMultiplier, "DemonGodBossController.awakenedDamageMultiplier", 1.0f);
        SettingsValidation.Number(awakenedRegenPerSecond, "DemonGodBossController.awakenedRegenPerSecond", 0.0f);
        base.Start();

    }
    /// <summary>
    /// 覚醒したプレイヤーのオーラを体へ追従させる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        base.LateUpdate(deltaSeconds);
        // 戦闘中に満タンで出した妖精は、白黒が明けて一閃の判定が終わるまで残す。
        _blade?.ShowReady(!Cinematic && (BladeAvailable || _blade is { Striking: true, HitLanded: false }));
        _blade?.LateUpdate();
        if (_aura is not null && IsRuntimeReady) {

            Vector3 at = Player.Position + Vector3.UnitY * 0.9f;
            _aura.SetPosition(at.X, at.Y, at.Z);

        }

    }
    /// <summary>
    /// オーラを止めてから破棄する。
    /// </summary>
    public override void OnDestroy() {

        StopAura();
        _blade?.Dispose();
        base.OnDestroy();

    }
    /// <summary>
    /// プレイヤーを覚醒させる。以後このボスが受けるダメージを増やし、プレイヤーの体をオーラで包む。
    /// </summary>
    internal void AwakenPlayer() {

        PlayerAwakened = true;
        StopAura();
        if (awakenedAura.Length > 0) {

            string element = BossCinematicPlayer.ElementName(Player.Element);
            _aura = CreateCinematicParticle(awakenedAura.Replace("{Element}", element, StringComparison.Ordinal), Player.Position);

        }

        Player.GameObject.GetComponent<CharacterOutline>()?.Show(
            Player.GetElementLightColor("flash"),
            Player.GetElementLightColor("orb"),
            Player.GetElementLightColor("burn"),
            Player.GetElementLightColor("void"));

    }
    /// <summary>
    /// 覚醒した後の戦闘中、ゲージが溜まっていれば光の刃の入力を受けて一閃する。刃の動きも進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        base.Update(deltaSeconds);
        if (_blade is not { } blade || !PlayerAwakened) {

            return;

        }

        // 覚醒した後の戦闘中は、プレイヤーのHPが少しずつ戻る。
        if (!Cinematic && Player is { IsAlive: true } player) {

            player.RecoverHealth(awakenedRegenPerSecond * deltaSeconds);

        }

        bool pressed = blade.ReadPressed();
        if (pressed && BladeAvailable && Player is { IsAlive: true }) {

            blade.Begin(scripted: false);

        }

        // 初回の一閃の充填と進行は覚醒の台本に任せる。演出（QTEとその前後など）の間はゲージを溜めない。
        if (CurrentState is not DemonGodJudgmentState) {

            blade.Tick(RealDelta, recharge: !Cinematic);

        }

    }

    /// <summary>
    /// 覚醒したプレイヤーから受けるダメージを増やしてから、共通の区切りの制限を通す。
    /// </summary>
    /// <param name="damage">減らすHP</param>
    /// <returns>実際に減ったHP</returns>
    protected override float ApplyHealthDamage(float damage) => base.ApplyHealthDamage(PlayerAwakened ? damage * awakenedDamageMultiplier : damage);
    /// <summary>
    /// 決着の演出へ操作やカメラを渡す前に、戦闘中の一閃が借りていた操作を戻す。
    /// </summary>
    /// <param name="damage">受けた被弾の情報</param>
    protected override void OnDamaged(DamageInfo damage) {

        if (_blade is { BattleStriking: true } blade && Health.Current <= Stages.Boundary(StageIndex)) {

            blade.End();

        }
        base.OnDamaged(damage);

    }
    /// <summary>
    /// QTEの入力を用意し、浮いたまま動くよう重力を止める。
    /// </summary>
    protected override void OnBossStarted() {

        InputActionMap map = Input.GetActionMap("Player");
        _inputReader = new BossInputReader(map.GetAction("Attack"), map.GetAction("HeavyAttack"), Core, Input);
        _blade = new AwakenBlade(this, AwakenBladeSettings.Load(AssetManager, awakenBlade), Input);
        SuspendGravity = true;

    }
    /// <summary>
    /// 瞬間移動する動き方を作る。
    /// </summary>
    /// <returns>動き方</returns>
    private protected override BossLocomotion CreateLocomotion() {

        DemonGodWarpSettings settings = DataSerializer.Load<DemonGodWarpSettings>(AssetManager, warp);
        settings.Validate(warp);
        _warp = new DemonGodWarp(settings);
        return new DemonGodLocomotion(this, settings, _warp);

    }
    /// <summary>
    /// 再戦では覚醒とオーラを解き、浮いたまま戦えるよう重力を止め直す。
    /// </summary>
    protected override void OnBossReset() {

        PlayerAwakened = false;
        StopAura();
        _blade?.Reset();
        Player.GameObject.GetComponent<CharacterOutline>()?.Hide();
        SuspendGravity = true;

    }
    /// <summary>
    /// 無効化した時はオーラを残さない。
    /// </summary>
    /// <param name="active">有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _blade?.End();
            StopAura();

        }

    }

    /// <summary>
    /// 覚醒のオーラを止める。
    /// </summary>
    private void StopAura() {

        _aura?.Dispose();
        _aura = null;

    }

}
