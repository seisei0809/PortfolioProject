using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の待機・突撃・帰還の位置を更新し、攻撃の到達を通知する。描画は同じObjectのParticleEmitterへ任せる。
/// </summary>
[SceneComponent("FairyCompanion")]
public sealed class FairyCompanion : Component, ICombatRestartable, IFairyFlightBody {

    /// <summary>
    /// 追従するPlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? owner = null;
    /// <summary>
    /// TimelineのFairyイベントから指定される番号を保持する。
    /// </summary>
    [SerializeField]
    private int slot = 0;
    /// <summary>
    /// Playerの足元から見た周回の中心（右・上・前）を保持する。
    /// </summary>
    [SerializeField]
    private float[] followOffset = [0.6f, 1.5f, -0.3f];
    /// <summary>
    /// 周回の半径を保持する。
    /// </summary>
    [SerializeField]
    private float orbitRadius = 0.25f;
    /// <summary>
    /// 1秒あたりの周回数を保持する。
    /// </summary>
    [SerializeField]
    private float orbitFrequency = 0.5f;
    /// <summary>
    /// 周回の開始角度（度）を保持する。複数の妖精が同じ動きにならないようにずらす。
    /// </summary>
    [SerializeField]
    private float orbitPhase = 0.0f;
    /// <summary>
    /// 周回位置への追従の速さを保持する。
    /// </summary>
    [SerializeField]
    private float followSharpness = 8.0f;
    /// <summary>
    /// 命中点を通り抜ける距離を保持する。
    /// </summary>
    [SerializeField]
    private float passDistance = 0.8f;
    /// <summary>
    /// 命中点から周回位置へ戻る秒数を保持する。
    /// </summary>
    [SerializeField]
    private float returnSeconds = 0.5f;
    /// <summary>
    /// 飛び始めにEffectへ送るFlag名を保持する。
    /// </summary>
    [SerializeField]
    private string strikeFlag = "strike";
    /// <summary>
    /// 命中点へ到達した時にEffectへ送るFlag名を保持する。
    /// </summary>
    [SerializeField]
    private string arriveFlag = "arrive";

    /// <summary>
    /// 流れ込みの始まりで、追従位置から流れの経路へ移し終えるまでの秒数を保持する。
    /// </summary>
    private const float StreamBlendSeconds = 0.2f;
    /// <summary>
    /// Start時に接続した所有者（Character）をまとめて保持する。接続前はnull。
    /// </summary>
    private FairyOwnerBindings? _bound;
    /// <summary>
    /// 見た目を描くParticleEmitterを保持する。
    /// </summary>
    private ParticleEmitter? _emitter;
    /// <summary>
    /// 現在の妖精のWorld位置を保持する。
    /// </summary>
    private Vector3 _position;
    /// <summary>
    /// 流れ込みが始まってからの経過秒数を保持する。始まりで位置が飛ばないよう、追従位置から流れの位置へ移すのに使う。
    /// </summary>
    private float _streamBlendElapsed;
    /// <summary>
    /// 現在の飛行区間を保持する。区間が自分の状態を持つ。
    /// </summary>
    private IFairyFlightPhase _phase = HoverFairyFlightPhase.Instance;
    /// <summary>
    /// 飛行中に成立した次の発射を順番に保持する。現在の命中を取り消さない。
    /// </summary>
    private readonly Queue<FairyStrike> _pendingStrikes = [];
    /// <summary>
    /// 現在の飛行区間の経過秒数を保持する。
    /// </summary>
    private float _phaseElapsed;
    /// <summary>
    /// 現在の周回の中心の決め方（Player周回・接点の周回・接点への流れ込み）を保持する。
    /// </summary>
    private IFairyHome _home = FairyOrbitHome.Instance;
    /// <summary>
    /// 接点の周りを回る周回の調整値を保持する。接点の周回に切り替えた時だけ使う。
    /// </summary>
    private readonly FairyGatherHome _gatherHome = new();
    /// <summary>
    /// 接点への流れ込みの調整値を保持する。流れ込みに切り替えた時だけ使う。
    /// </summary>
    private readonly FairyStreamHome _streamHome = new();
    /// <summary>
    /// 周回の経過秒数を保持する。
    /// </summary>
    private float _time;
    /// <summary>
    /// 位置を初期化済みかを保持する。
    /// </summary>
    private bool _initialized;
    /// <summary>
    /// Start前に指定されたEffectを保持する。Startで適用する。
    /// </summary>
    private string? _pendingEffect;
    /// <summary>
    /// 演出に一時的に所有されている間の飛行の権利を保持する。通常の飛行より優先する。
    /// </summary>
    private FairyCinematicFlight? _cinematic;
    /// <summary>
    /// 妖精の飛行と粒子の時間倍率を取得する。
    /// </summary>
    private WorldTime? _worldTime;

    /// <summary>
    /// 追従するPlayerのGameObjectを取得する。
    /// </summary>
    public GameObject? Owner => owner;
    /// <summary>
    /// TimelineのFairyイベントから指定される番号を取得する。
    /// </summary>
    public int Slot => slot;
    /// <summary>
    /// 現在の妖精のWorld位置を取得する。
    /// </summary>
    public Vector3 Position => _position;
    /// <summary>
    /// Playerのそばにいて、次の指示で飛べるかを取得する。周回中と戻っている途中が該当する。
    /// </summary>
    public bool IsAvailable => _cinematic is null && _phase.IsAvailable && IsEffectivelyActive;
    /// <summary>
    /// 通常攻撃の次の発射を予約できるかを取得する。演出の所有中や無効化中は受けない。
    /// </summary>
    internal bool CanAcceptStrike => _bound is not null && _cinematic is null && IsEffectivelyActive && Bound.Owner.IsCombatActive;
    /// <summary>
    /// 複製元の共通設定と番号別の配置を開始前に接続する。
    /// </summary>
    /// <param name="actor">所有するプレイヤー</param>
    /// <param name="index">妖精の番号</param>
    /// <param name="settings">検証済みの飛行設定</param>
    internal void Configure(GameObject actor, int index, PlayerCompanionSettings settings) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("FairyCompanionの設定はStartより前に行ってください。");

        }
        PlayerCompanionSlot layout = settings.Slots[index];
        owner = actor;
        slot = index;
        followOffset = (float[])layout.Offset.Clone();
        orbitRadius = settings.Radius;
        orbitFrequency = layout.Frequency;
        orbitPhase = layout.Phase;
        followSharpness = settings.Sharpness;
        passDistance = settings.PassDistance;
        returnSeconds = settings.ReturnSeconds;
        strikeFlag = settings.StrikeFlag;
        arriveFlag = settings.ArriveFlag;

    }
    /// <summary>
    /// 参照を解決する。
    /// </summary>
    public override void Start() {

        SettingsValidation.NotNull(owner, "FairyCompanion.owner", "所有者を指定してください。");
        SettingsValidation.Require(slot >= 0, "FairyCompanion.slot", "0以上を指定してください。");
        SettingsValidation.NotNull(followOffset, "FairyCompanion.followOffset", "三つの有限値を指定してください。");
        SettingsValidation.Require(followOffset.Length == 3 && followOffset.All(float.IsFinite),
            "FairyCompanion.followOffset", "三つの有限値を指定してください。");
        SettingsValidation.Require(!(orbitRadius < 0.0f), "FairyCompanion.orbitRadius", "0以上を指定してください。");
        SettingsValidation.Require(!(followSharpness <= 0.0f), "FairyCompanion.followSharpness", "0より大きい値を指定してください。");
        SettingsValidation.Require(!(passDistance < 0.0f), "FairyCompanion.passDistance", "0以上を指定してください。");
        SettingsValidation.Require(!(returnSeconds <= 0.0f), "FairyCompanion.returnSeconds", "0より大きい値を指定してください。");

        _bound = new FairyOwnerBindings { Owner = owner.RequireComponent<Character>("FairyCompanion.ownerにはCharacterが必要です。") };
        _emitter = GameObject.GetComponent<ParticleEmitter>();
        _worldTime = Scene.GetComponents<WorldTime>().FirstOrDefault();
        // 粒子を再生し始める前に、所有者の周りの初期位置を確定する。
        if (Bound.Owner.IsRuntimeReady) {

            _position = HomePosition();
            _initialized = true;
            SyncTransformPosition();

        }
        if (_pendingEffect is not null) {

            _emitter?.SetEffect(_pendingEffect);
            _pendingEffect = null;

        }

        // 再戦時に周回位置へ戻せるよう、戦闘の登録表へ自分を加える。
        CombatRegistry.For(Scene).AddRestartable(this);

    }
    /// <summary>
    /// 再戦時に周回位置へ戻す順序を取得する。Cameraの後に戻す。
    /// </summary>
    int ICombatRestartable.RestartOrder => 1;
    /// <summary>
    /// 再戦時に周回位置へ戻す。
    /// </summary>
    void ICombatRestartable.RestartCombat() => ResetPosition();
    /// <summary>
    /// 待機中は周回し、攻撃中は飛行区間に沿って動く。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is not { } bound || !bound.Owner.IsRuntimeReady) {

            return;

        }

        if (_cinematic is not null) {

            return;

        }

        // 粒子の再生が止まっている間は、軌道と攻撃の予約も進めない。
        deltaSeconds *= _worldTime?.GetScale(TimeGroups.Fairy) ?? 1.0f;
        if (deltaSeconds <= 0.0f) {

            return;

        }

        _time += deltaSeconds;
        Vector3 home = HomePosition();
        if (!_initialized) {

            _position = home;
            _initialized = true;

        }

        _phaseElapsed += deltaSeconds;
        if (!bound.Owner.IsAlive) {

            ResetPosition();
            return;

        }
        _phase.Tick(this, home, deltaSeconds);
        if (_phase.IsAvailable && _pendingStrikes.TryDequeue(out FairyStrike next)) {

            BeginStrike(next);

        }
        SyncTransformPosition();

    }
    /// <summary>
    /// 妖精の時間グループの倍率を粒子にも反映する。
    /// </summary>
    public override void PrePhysicsUpdate() => _emitter?.SetTimeScale(_worldTime?.GetScale(TimeGroups.Fairy) ?? 1.0f);
    /// <summary>
    /// 見た目のEffectを属性に合わせて差し替える。
    /// </summary>
    /// <param name="effect">再生するParticle AssetのPath</param>
    public void SetEffect(string effect) {

        if (_emitter is null) {

            _pendingEffect = effect;
            return;

        }

        _emitter.SetEffect(effect);

    }
    /// <summary>
    /// 周回位置へ瞬時に戻す。再戦時に使う。
    /// </summary>
    public void ResetPosition() {

        _cinematic = null;
        while (_pendingStrikes.TryDequeue(out FairyStrike pending)) {

            pending.Flight.Release();

        }
        _phase.Cancel();
        _phase = HoverFairyFlightPhase.Instance;
        _home = FairyOrbitHome.Instance;
        _streamBlendElapsed = 0.0f;
        _initialized = false;

    }
    /// <summary>
    /// 個別に破棄された場合も到着通知と攻撃実体を取り消す。
    /// </summary>
    public override void OnDestroy() {

        CombatRegistry.For(Scene).RemoveRestartable(this);
        ResetPosition();

    }

    /// <summary>
    /// 個別の無効化で、所有者が残っていても攻撃実体を返す。
    /// </summary>
    /// <param name="active">実効有効状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            ResetPosition();

        }

    }

    /// <summary>
    /// 飛行の軌跡を受け取り、現在の攻撃中なら次の発射として保持する。
    /// </summary>
    /// <param name="strike">この妖精の発射指示</param>
    internal void Strike(FairyStrike strike) {

        if (!CanAcceptStrike || strike.Flight.ArriveSeconds <= 0.0f || strike.DelaySeconds < 0.0f) {

            strike.Flight.Release();
            return;

        }
        // 指示時の狙いと向きを先に固定し、現在の攻撃が終わるまで保持する。
        strike.Flight.Prepare(this);
        if (!_phase.IsAvailable || _pendingStrikes.Count > 0) {

            _pendingStrikes.Enqueue(strike);
            return;

        }
        BeginStrike(strike);

    }
    /// <summary>
    /// 進行中の攻撃を取り消し、現在位置を保ったまま演出へ飛行を渡す。
    /// </summary>
    /// <returns>一度だけ返却できる所有権</returns>
    internal FairyCinematicFlight AcquireCinematicFlight() {

        if (_cinematic is not null) {

            throw new InvalidOperationException("妖精の飛行はすでに別の演出が制御しています。");

        }

        Vector3 current = Position;
        ResetPosition();
        _initialized = true;
        _position = current;
        _cinematic = new FairyCinematicFlight(this);
        return _cinematic;

    }
    /// <summary>
    /// 指定の演出が、この妖精の現在の所有者かを確認する。
    /// </summary>
    /// <param name="flight">確認する演出の所有権</param>
    /// <returns>現在の所有者ならtrue</returns>
    internal bool OwnsCinematic(FairyCinematicFlight flight) => _cinematic == flight;
    /// <summary>
    /// 演出の所有中に、位置を反映しEmitterを同じ個体へ追従させる。
    /// </summary>
    /// <param name="position">有限のWorld位置</param>
    internal void WriteCinematicPosition(Vector3 position) {

        _position = position;
        SyncTransformPosition();
        GameObject.GetComponent<ParticleEmitter>()?.SynchronizePosition();

    }
    /// <summary>
    /// 演出の所有を返し、通常の周回へ現在位置から戻す。
    /// </summary>
    internal void ReleaseCinematic() {

        _cinematic = null;
        _phase = HoverFairyFlightPhase.Instance;
        _phaseElapsed = 0.0f;

    }
    /// <summary>
    /// 妖精を、Playerの周回ではなく接点の周りの周回へ切り替える。
    /// </summary>
    /// <param name="center">周回の中心のWorld位置</param>
    /// <param name="radiusScale">周回半径の倍率</param>
    internal void GatherAround(Vector3 center, float radiusScale) {

        _gatherHome.Set(center, radiusScale);
        _home = _gatherHome;

    }
    /// <summary>
    /// 妖精を、出発点から接点へ流れ込んで戻る周回へ切り替える。
    /// </summary>
    /// <param name="origin">流れの出発点のWorld位置</param>
    /// <param name="contact">流れ込む先の接点のWorld位置</param>
    /// <param name="streamSeconds">1周にかける秒数</param>
    /// <param name="radiusScale">周回半径の倍率</param>
    internal void GatherIntoStream(Vector3 origin, Vector3 contact, float streamSeconds, float radiusScale) {

        _streamHome.Set(origin, contact, streamSeconds, radiusScale);
        _home = _streamHome;

    }
    /// <summary>
    /// 接点への集合を解き、Playerの周回へ戻す。
    /// </summary>
    internal void ReleaseGather() {

        _home = FairyOrbitHome.Instance;

    }

    /// <summary>
    /// 飛行区間を切り替え、経過秒数を0へ戻す。
    /// </summary>
    /// <param name="phase">次に開始する妖精の飛行区間</param>
    private void SwitchPhase(IFairyFlightPhase phase) {

        _phase = phase;
        _phaseElapsed = 0.0f;

    }
    /// <summary>
    /// 前の飛行が命中を終えた位置から、保存した次の指示を開始する。
    /// </summary>
    /// <param name="strike">開始する発射指示</param>
    private void BeginStrike(FairyStrike strike) {

        IFairyFlight flight = strike.Flight;
        // 帰還の区間を片付け、位置を飛ばさず現在位置から次の発射を始める。
        _phase.Cancel();
        if (strike.DelaySeconds <= 0.0f) {

            LaunchFlight(flight);
            return;

        }

        SwitchPhase(new WaitFairyFlightPhase(flight, strike.DelaySeconds));

    }
    /// <summary>
    /// 軌跡の飛び出しを作り、その区間へ移る。Effectの発射Flagも送る。
    /// </summary>
    /// <param name="flight">飛び出す1体分の軌跡</param>
    private void LaunchFlight(IFairyFlight flight) {

        SwitchPhase(flight.Launch(this));
        SendFlag(strikeFlag);

    }
    /// <summary>
    /// Effectへ状態切り替えのFlagを送る。Effectの差し替え直後で再生前なら送らない。
    /// </summary>
    /// <param name="flag">問い合わせるまたは変更する判定Flag</param>
    private void SendFlag(string flag) {

        if (!string.IsNullOrWhiteSpace(flag) && _emitter?.IsPlaying == true) {

            _emitter.SetFlag(flag, true);

        }

    }
    /// <summary>
    /// 現在の周回の中心から、この時刻の周回位置を求める。
    /// </summary>
    /// <returns>周回位置</returns>
    private Vector3 HomePosition() {

        FairyHomeInput input = new() {
            Time = _time,
            OwnerPosition = Bound.Owner.Position,
            OwnerForward = Bound.Owner.Forward,
            Orbit = new FairyOrbitSettings() {
                Radius = orbitRadius,
                Frequency = orbitFrequency,
                PhaseDegrees = orbitPhase,
                Offset = new Vector3(followOffset[0], followOffset[1], followOffset[2])
            }
        };
        return _home.Evaluate(input);

    }
    /// <summary>
    /// 現在の飛行位置を粒子が参照するTransformへ反映する。
    /// </summary>
    private void SyncTransformPosition() {

        float[] position = GameObject.Transform.Position;
        position[0] = _position.X;
        position[1] = _position.Y;
        position[2] = _position.Z;

    }

    /// <summary>
    /// Start時に固定した所有者を取得する。接続前に触れた場合は原因の分かる例外にする。
    /// </summary>
    private FairyOwnerBindings Bound => _bound ?? throw new InvalidOperationException("FairyCompanionは開始されていません。");
    /// <summary>
    /// 現在の飛行区間の経過秒数を取得する。
    /// </summary>
    float IFairyFlightBody.PhaseElapsed => _phaseElapsed;
    /// <summary>
    /// 命中点を通り抜ける距離を取得する。
    /// </summary>
    float IFairyFlightBody.PassDistance => passDistance;
    /// <summary>
    /// 命中点から周回位置へ戻る秒数を取得する。
    /// </summary>
    float IFairyFlightBody.ReturnSeconds => returnSeconds;
    /// <summary>
    /// 所有者の攻撃の基準点を取得する。
    /// </summary>
    Vector3 IFairyFlightBody.OwnerAimPoint => Bound.Owner.AimPoint;
    /// <summary>
    /// 所有者の正面の向きを取得する。
    /// </summary>
    Vector3 IFairyFlightBody.OwnerForward => Bound.Owner.Forward;
    /// <summary>
    /// 所有者の体の半径を取得する。
    /// </summary>
    float IFairyFlightBody.OwnerBodyRadius => Bound.Owner.Settings.BodyRadius;
    /// <summary>
    /// 妖精のWorld位置を設定する。
    /// </summary>
    /// <param name="position">有限のWorld位置</param>
    void IFairyFlightBody.SetPosition(Vector3 position) {

        _position = position;

    }
    /// <summary>
    /// 周回位置へなめらかに近づける。流れ込み中は追従の遅れで折り返しが接点の手前になるため、短い時間で流れの経路そのものへ移し、以後は経路上に置く。
    /// </summary>
    /// <param name="home">妖精が帰還する待機位置</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    void IFairyFlightBody.Follow(Vector3 home, float deltaSeconds) {

        float blend = GameMath.ExpBlend(followSharpness, deltaSeconds);
        _position = Vector3.Lerp(_position, home, blend);
        if (_home.BlendsIntoPath) {

            _streamBlendElapsed += deltaSeconds;
            float k = Math.Clamp(_streamBlendElapsed / StreamBlendSeconds, 0.0f, 1.0f);
            _position = Vector3.Lerp(_position, home, GameMath.SmoothStep(k));

        } else {

            _streamBlendElapsed = 0.0f;

        }

    }
    /// <summary>
    /// 飛行区間を切り替える。
    /// </summary>
    /// <param name="phase">次に開始する飛行区間</param>
    void IFairyFlightBody.EnterPhase(IFairyFlightPhase phase) => SwitchPhase(phase);
    /// <summary>
    /// 待ちの後に、軌跡の発射区間へ入る。
    /// </summary>
    /// <param name="flight">発射する1体分の軌跡</param>
    void IFairyFlightBody.BeginFlight(IFairyFlight flight) => LaunchFlight(flight);
    /// <summary>
    /// 到着時のEffect Flagを送る。
    /// </summary>
    void IFairyFlightBody.SendArriveFlag() => SendFlag(arriveFlag);

}
