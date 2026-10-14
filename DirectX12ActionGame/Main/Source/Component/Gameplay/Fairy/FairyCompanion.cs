using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerのまわりを飛び回る妖精。Fairyイベントで突撃の到達、または横払いの移動区間を通知して戻ってくる。 見た目は同じGameObjectのParticleEmitterが担当し、このComponentはGameObjectの位置と、属性に合わせたEffectの切り替えだけを行う。 飛行は常に現在位置から始めるため、待機中・帰還中のどこから飛んでも位置が飛ばない。
/// </summary>
[SceneComponent("FairyCompanion")]
public sealed class FairyCompanion : Component {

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
    /// 追従するPlayerを保持する。
    /// </summary>
    private Character? _owner;
    /// <summary>
    /// 行きの曲線と1回だけの到着通知を保持する。
    /// </summary>
    private readonly BezierFlight _outFlight = new();
    /// <summary>
    /// 見た目を描くParticleEmitterを保持する。
    /// </summary>
    private ParticleEmitter? _emitter;
    /// <summary>
    /// 現在の妖精のWorld位置を保持する。
    /// </summary>
    private Vector3 _position;
    /// <summary>
    /// 現在の飛行区間を保持する。
    /// </summary>
    private IFairyFlightPhase _phase = HoverFairyFlightPhase.Instance;
    /// <summary>
    /// 現在の飛行区間の経過秒数を保持する。
    /// </summary>
    private float _phaseElapsed;
    /// <summary>
    /// 飛び始めるまでの待ち秒数を保持する。
    /// </summary>
    private float _delaySeconds;
    /// <summary>
    /// 行きの所要秒数を保持する。
    /// </summary>
    private float _outSeconds;
    /// <summary>
    /// 現在の飛行区間の開始位置を保持する。
    /// </summary>
    private Vector3 _from;
    /// <summary>
    /// 飛び出す向きのOffset（Playerから見た右・上・前）を保持する。
    /// </summary>
    private Vector3 _launchLocal;
    /// <summary>
    /// 対象へ入ってくる向きのOffset（Playerから見た右・上・前）を保持する。
    /// </summary>
    private Vector3 _approachLocal;
    /// <summary>
    /// 飛ぶ曲線を、Playerから対象への軸まわりに回す角度（度）を保持する。
    /// </summary>
    private float _fanDegrees;
    /// <summary>
    /// 飛び出す向きのWorld Offsetを保持する。飛び始めた時に決める。
    /// </summary>
    private Vector3 _launch;
    /// <summary>
    /// 対象へ入ってくる向きのWorld Offsetを保持する。飛び始めた時に決める。
    /// </summary>
    private Vector3 _approach;
    /// <summary>
    /// 飛んでいく対象のCharacterを保持する。いない場合は固定位置へ飛ぶ。
    /// </summary>
    private Character? _target;
    /// <summary>
    /// 対象がいない場合の目標位置を保持する。
    /// </summary>
    private Vector3 _fixedPoint;
    /// <summary>
    /// 到達した時に呼ぶ処理を保持する。
    /// </summary>
    private Action<FairyCompanion>? _onArrive;
    /// <summary>
    /// 帰りの曲線の制御点を保持する。命中点の先へ置き、通り抜けてから戻る弧にする。
    /// </summary>
    private Vector3 _returnControl;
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
    /// 横薙ぎ専用の曲線設定を保持する。nullなら従来の突撃。
    /// </summary>
    private FairySweepSettings? _sweep;
    /// <summary>
    /// 横薙ぎを開始した時の前方向を保持する。
    /// </summary>
    private Vector3 _sweepForward;
    /// <summary>
    /// 発射時に固定した横払いの中心を保持する。
    /// </summary>
    private Vector3 _sweepCenter;
    /// <summary>
    /// 前Frameの爪の位置を保持し、Frame間の接触も判定できるようにする。
    /// </summary>
    private Vector3 _sweepPrevious;
    /// <summary>
    /// 平行な爪の高さのOffsetを保持する。
    /// </summary>
    private float _sweepLane;
    /// <summary>
    /// 弧に沿って一回限りの爪Effectを移動する処理を保持する。
    /// </summary>
    private Action<Vector3, Vector3>? _onSweepMove;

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
    public bool IsAvailable => _phase.IsAvailable;

    /// <summary>
    /// 現在の区間の経過秒数を取得する。
    /// </summary>
    internal float PhaseElapsed => _phaseElapsed;
    /// <summary>
    /// 発射前の待ち秒数を取得する。
    /// </summary>
    internal float DelaySeconds => _delaySeconds;

    /// <summary>
    /// 参照を解決する。
    /// </summary>
    public override void Start() {

        if (owner is null || slot < 0 || followOffset is not { Length: 3 } || followOffset.Any(value => !float.IsFinite(value)) || orbitRadius < 0.0f || followSharpness <= 0.0f || passDistance < 0.0f || returnSeconds <= 0.0f) {

            throw new InvalidDataException("FairyCompanion settings are invalid.");

        }

        _owner = owner.GetComponent<Character>() ?? throw new InvalidDataException("FairyCompanion.owner must have a Character.");
        _emitter = GameObject.GetComponent<ParticleEmitter>();
        if (_pendingEffect is not null) {

            _emitter?.SetEffect(_pendingEffect);
            _pendingEffect = null;

        }

    }
    /// <summary>
    /// 待機中は周回し、攻撃中は行き・帰りの曲線に沿って動く。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_owner is null || !_owner.IsRuntimeReady) {

            return;

        }

        _time += deltaSeconds;
        Vector3 home = HomePosition();
        if (!_initialized) {

            _position = home;
            _initialized = true;

        }

        _phaseElapsed += deltaSeconds;
        _phase.Tick(this, home, deltaSeconds);
        float[] position = GameObject.Transform.Position;
        position[0] = _position.X;
        position[1] = _position.Y;
        position[2] = _position.Z;

    }
    /// <summary>
    /// 命中位置と経路を固定して妖精の発射・掃引を開始する。
    /// </summary>
    /// <param name = "request">呼び出し時に固定した実行情報</param>
    public void Strike(FairyStrike request) {

        Character? target = request.Target;
        Vector3 fixedPoint = request.FixedPoint;
        Vector3 launch = request.Launch;
        Vector3 approach = request.Approach;
        float fanDegrees = request.FanDegrees;
        float delaySeconds = request.DelaySeconds;
        float arriveSeconds = request.ArriveSeconds;
        Action<FairyCompanion>? onArrive = request.OnArrive;
        FairySweepSettings? sweep = request.Sweep;
        float sweepLane = request.SweepLane;
        Action<Vector3, Vector3>? onSweepMove = request.OnSweepMove;
        if (_owner is null || arriveSeconds <= 0.0f || delaySeconds < 0.0f) {

            return;

        }

        _target = target;
        _fixedPoint = fixedPoint;
        _launchLocal = launch;
        _approachLocal = approach;
        _fanDegrees = fanDegrees;
        _delaySeconds = delaySeconds;
        _outSeconds = arriveSeconds;
        _onArrive = onArrive;
        _sweep = sweep;
        _sweepLane = sweepLane;
        _onSweepMove = onSweepMove;
        if (sweep is not null) {

            // 妖精の遅延や対象の移動で払いの面を曲げず、発射時の位置と向きへ全員を揃える。
            _sweepCenter = TargetPoint();
            Vector3 toTarget = _sweepCenter - _owner.AimPoint;
            toTarget.Y = 0.0f;
            _sweepForward = toTarget.LengthSquared() > 1.0e-6f ? Vector3.Normalize(toTarget) : _owner.Forward;
            _sweepPrevious = SweepPoint(0.0f);

        }

        EnterPhase(WaitFairyFlightPhase.Instance);
        if (delaySeconds <= 0.0f) {

            BeginOut();

        }

    }
    /// <summary>
    /// 見た目のEffectを属性に合わせて差し替える。
    /// </summary>
    /// <param name = "effect">再生するParticle AssetのPath</param>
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

        _outFlight.Cancel();
        _phase = HoverFairyFlightPhase.Instance;
        _onArrive = null;
        _onSweepMove = null;
        _sweep = null;
        _initialized = false;

    }

    /// <summary>
    /// 現在位置から行きの曲線を始める。曲線の向きはこの時点のPlayerの向きと対象の位置で決める。
    /// </summary>
    internal void BeginOut() {

        _from = _position;
        if (_sweep is not null) {

            EnterPhase(SweepFairyFlightPhase.Instance);
            SendFlag(strikeFlag);
            return;

        }

        Vector3 axis = TargetPoint() - _from;
        Quaternion fan = axis.LengthSquared() > 1.0e-6f ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), _fanDegrees * MathF.PI / 180.0f) : Quaternion.Identity;
        _launch = Vector3.Transform(ToWorld(_launchLocal), fan);
        _approach = Vector3.Transform(ToWorld(_approachLocal), fan);
        _outFlight.Begin(_outSeconds, k => {

            Vector3 end = TargetPoint();
            return ProjectileFlight.Cubic(_from, _from + _launch, end + _approach, end, k * k);

        }, CompleteOut);
        EnterPhase(OutFairyFlightPhase.Instance);
        SendFlag(strikeFlag);

    }
    /// <summary>
    /// 周回位置へなめらかに近づく。
    /// </summary>
    /// <param name = "home">妖精が帰還する待機位置</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Follow(Vector3 home, float deltaSeconds) {

        float blend = 1.0f - MathF.Exp(-followSharpness * deltaSeconds);
        _position = Vector3.Lerp(_position, home, blend);

    }
    /// <summary>
    /// 共通の飛行部品から現在位置を取得する。
    /// </summary>
    internal void UpdateOut() {

        _position = _outFlight.Sample(_phaseElapsed);

    }
    /// <summary>
    /// 手元から払いの始点へ集まり、命中位置を水平に横切ってから自然に帰還する。
    /// </summary>
    internal void UpdateSweep() {

        FairySweepSettings sweep = _sweep!;
        float t = Math.Clamp((_phaseElapsed - sweep.EntrySeconds) / sweep.Seconds, 0.0f, 1.0f);
        Vector3 point = SweepPoint(t);
        if (_phaseElapsed < sweep.EntrySeconds) {

            float entry = Math.Clamp(_phaseElapsed / sweep.EntrySeconds, 0.0f, 1.0f);
            _position = Vector3.Lerp(_from, point, entry * entry * (3.0f - 2.0f * entry));
            return;

        }

        _position = point;
        _onSweepMove?.Invoke(_sweepPrevious, point);
        _sweepPrevious = point;
        if (_phaseElapsed >= _outSeconds && _onArrive is not null) {

            Action<FairyCompanion> onArrive = _onArrive;
            _onArrive = null;
            onArrive(this);

        }

        if (t >= 1.0f) {

            _onSweepMove = null;
            _from = _position;
            _returnControl = _position + Vector3.UnitY * passDistance;
            EnterPhase(ReturnFairyFlightPhase.Instance);
            SendFlag(arriveFlag);

        }

    }
    /// <summary>
    /// 帰りの曲線を進める。終点は毎Frameの周回位置なので、Playerが動いても戻る先がずれない。
    /// </summary>
    /// <param name = "home">妖精が帰還する待機位置</param>
    internal void UpdateReturn(Vector3 home) {

        float k = Math.Clamp(_phaseElapsed / returnSeconds, 0.0f, 1.0f);
        // 命中直後は速く、周回位置の手前でゆっくりになるEase Out。
        float eased = 1.0f - (1.0f - k) * (1.0f - k);
        float u = 1.0f - eased;
        _position = _from * (u * u) + _returnControl * (2.0f * u * eased) + home * (eased * eased);
        if (k >= 1.0f) {

            EnterPhase(HoverFairyFlightPhase.Instance);

        }

    }

    /// <summary>
    /// 到着位置から帰路へ切り替えて命中を通知する。
    /// </summary>
    /// <param name = "end">到着位置</param>
    private void CompleteOut(Vector3 end) {

        _position = end;
        // 帰りは対象へ入ってきた向きのまま少し通り抜け、上へ抜ける弧にする。
        Vector3 direction = -_approach;
        direction = direction.LengthSquared() > 1.0e-6f ? Vector3.Normalize(direction) : _owner!.Forward;
        _returnControl = end + direction * passDistance + Vector3.UnitY * passDistance;
        _from = end;
        EnterPhase(ReturnFairyFlightPhase.Instance);
        SendFlag(arriveFlag);
        Action<FairyCompanion>? onArrive = _onArrive;
        _onArrive = null;
        onArrive?.Invoke(this);

    }
    /// <summary>
    /// 固定した払いの面で水平な位置を求める。符号だけで左右を反転する。
    /// </summary>
    /// <param name = "progress">飛行区間内の進行率</param>
    /// <returns>Playerの体より前へ収めた爪のWorld位置</returns>
    private Vector3 SweepPoint(float progress) {

        FairySweepSettings sweep = _sweep!;
        float angle = (progress - 0.5f) * sweep.Degrees * MathF.PI / 180.0f;
        Vector3 right = new(_sweepForward.Z, 0.0f, -_sweepForward.X);
        Vector3 point = _sweepCenter + right * (MathF.Sin(angle) * sweep.Radius) + Vector3.UnitY * _sweepLane;
        float distanceFromOwner = Vector3.Dot(point - _owner!.AimPoint, _sweepForward);
        return point + _sweepForward * MathF.Max(0.0f, _owner.Settings.BodyRadius - distanceFromOwner);

    }
    /// <summary>
    /// 飛行区間を切り替え、経過秒数を0へ戻す。
    /// </summary>
    /// <param name = "phase">次に開始する妖精の飛行Phase</param>
    private void EnterPhase(IFairyFlightPhase phase) {

        _phase = phase;
        _phaseElapsed = 0.0f;

    }
    /// <summary>
    /// Effectへ状態切り替えのFlagを送る。Effectの差し替え直後で再生前なら送らない。
    /// </summary>
    /// <param name = "flag">問い合わせるまたは変更する判定Flag</param>
    private void SendFlag(string flag) {

        if (!string.IsNullOrWhiteSpace(flag) && _emitter?.IsPlaying == true) {

            _emitter.SetFlag(flag, true);

        }

    }
    /// <summary>
    /// 飛んでいく先の現在位置を求める。対象が動いても到達の瞬間に重なるよう毎Frame求め直す。
    /// </summary>
    /// <returns>目標位置</returns>
    private Vector3 TargetPoint() => _target is not null && _target.IsRuntimeReady ? _target.AimPoint : _fixedPoint;
    /// <summary>
    /// Playerの向きを基準にした周回位置を求める。
    /// </summary>
    /// <returns>周回位置</returns>
    private Vector3 HomePosition() {

        float angle = _time * orbitFrequency * MathF.PI * 2.0f + orbitPhase * MathF.PI / 180.0f;
        Vector3 center = _owner!.Position + ToWorld(new Vector3(followOffset[0], followOffset[1], followOffset[2]));
        // 水平の円に上下の揺れを重ね、同じ高さを回り続けないようにする。
        return center + new Vector3(MathF.Cos(angle) * orbitRadius, MathF.Sin(angle * 2.0f) * orbitRadius * 0.5f, MathF.Sin(angle) * orbitRadius);

    }
    /// <summary>
    /// Playerから見た右・上・前の値をWorldの向きへ変換する。
    /// </summary>
    /// <param name = "local">親Transform基準のLocal座標</param>
    /// <returns>Worldの向きのベクトル</returns>
    private Vector3 ToWorld(Vector3 local) {

        Vector3 forward = _owner!.Forward;
        Vector3 right = new(forward.Z, 0.0f, -forward.X);
        return right * local.X + Vector3.UnitY * local.Y + forward * local.Z;

    }

}
