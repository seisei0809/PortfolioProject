using Seisei3DActionGame.Rendering;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerとEnemyが共有する戦うActorの基底Component。 HP、重力つき移動、攻撃・被弾Colliderの同期、命中判定、Hit Stopを持ち、 入力やAIによる行動の決定は派生Componentへ任せる。
/// </summary>
public abstract class Character : Component, IFocusTarget, ICombatant {

    /// <summary>
    /// 調整値を書いたProfile JSONのPack内Pathを保持する。Characterの共通値は "character" に書く。
    /// </summary>
    [SerializeField]
    private string profile = string.Empty;
    /// <summary>
    /// 被弾用Colliderを持つGameObjectを保持する。nullなら被弾しない。
    /// </summary>
    [SerializeField]
    private GameObject? hurtbox = null;
    /// <summary>
    /// 攻撃用Triggerを持つGameObjectを保持する。nullなら攻撃判定を持たない。
    /// </summary>
    [SerializeField]
    private GameObject? hitbox = null;

    /// <summary>
    /// 1つの攻撃時間窓で命中済みのCharacterを保持する。同じ窓で二重に当てない。
    /// </summary>
    private readonly HashSet<Character> _hitCharacters = [];
    /// <summary>
    /// 起動時に解決したフォーカス描画対象を保持する。
    /// </summary>
    private ModelRenderer? _focusRenderer;
    /// <summary>
    /// Profileから読んだ共通の調整値を保持する。
    /// </summary>
    private CharacterSettings? _settings;
    /// <summary>
    /// 時間倍率を問い合わせるWorldTimeを保持する。Sceneにない場合はnullで、倍率は常に1。
    /// </summary>
    private WorldTime? _worldTime;
    /// <summary>
    /// HP計算部品を保持する。
    /// </summary>
    private CharacterHealth? _health;
    /// <summary>
    /// 移動部品を保持する。
    /// </summary>
    private CharacterMotor? _motor;
    /// <summary>
    /// 攻撃TriggerのCollider有効状態を切り替えるComponentを保持する。
    /// </summary>
    private PhysicsCollider? _hitCollider;
    /// <summary>
    /// 攻撃TriggerのRigidbodyを保持する。
    /// </summary>
    private Rigidbody? _hitBody;
    /// <summary>
    /// 被弾ColliderのRigidbodyを保持する。
    /// </summary>
    private Rigidbody? _hurtBody;
    /// <summary>
    /// 爪の連続接触判定に使う被弾形状を保持する。
    /// </summary>
    private PhysicsCollider? _hurtCollider;
    /// <summary>
    /// 現在有効な攻撃時間窓を保持する。nullなら攻撃判定なし。
    /// </summary>
    private TimelineWindow? _activeHitWindow;
    /// <summary>
    /// Hit Stopの残り秒数を保持する。
    /// </summary>
    private float _hitStopRemaining;
    /// <summary>
    /// 再戦時に戻す位置を保持する。
    /// </summary>
    private Vector3 _initialPosition;
    /// <summary>
    /// 再戦時に戻す論理Yawを保持する。
    /// </summary>
    private float _initialYaw;

    /// <summary>
    /// 陣営番号を取得する。
    /// </summary>
    public int Team => _settings?.Team ?? 0;
    /// <summary>
    /// 現在HPを取得する。
    /// </summary>
    public float HealthCurrent => Health.Current;
    /// <summary>
    /// 最大HPを取得する。
    /// </summary>
    public float HealthMaximum => Health.Maximum;
    /// <summary>
    /// HPが残っているかを取得する。
    /// </summary>
    public bool IsAlive => _health?.IsAlive == true;
    /// <summary>
    /// 足元のWorld位置を取得する。
    /// </summary>
    public Vector3 Position => Motor.Position - Vector3.UnitY * Settings.FootOffset;
    /// <summary>
    /// 論理Yawを取得する。
    /// </summary>
    public float Yaw => Motor.Yaw;
    /// <summary>
    /// 足元までの高さを取得する。
    /// </summary>
    public float FootOffset => Settings.FootOffset;
    /// <summary>
    /// Lock-onやCameraが狙うWorld位置を取得する。
    /// </summary>
    public Vector3 AimPoint => Position + Vector3.UnitY * Settings.AimHeight;
    /// <summary>
    /// 攻撃Colliderの中心のWorld位置を取得する。ジャスト回避で、攻撃から離れる向きを求めるために使う。
    /// </summary>
    public Vector3 HitboxPosition => Position + Motor.Forward * Settings.HitboxForward + Vector3.UnitY * Settings.HitboxHeight;
    /// <summary>
    /// このCharacterの時間倍率を取得する。WorldTimeが無ければ1。状態・移動・Timeline・Hit Stop・Animationの進みへ掛ける。
    /// </summary>
    public float TimeScale => _worldTime is null ? 1.0f : _worldTime.GetScale(Settings.TimeGroup, this);
    /// <summary>
    /// 論理ForwardのXZ方向を取得する。
    /// </summary>
    public Vector3 Forward => Motor.Forward;
    /// <summary>
    /// HUDへ表示する現在の行動名を取得する。
    /// </summary>
    public abstract string StateName { get; }
    /// <summary>
    /// Startが終わり、位置やHPを参照できるかを取得する。
    /// </summary>
    public bool IsRuntimeReady => _motor is not null;
    /// <summary>
    /// trueの間は被弾してもHPを減らさないかを取得または設定する。練習用の無敵に使う。命中・怯み・Hit Stopは通常どおり起きる。
    /// </summary>
    public bool KeepHealth { get; set; }
    /// <summary>
    /// 現在Damageを受け付けるかを取得する。
    /// </summary>
    public bool CanReceiveDamage => IsAlive && IsEffectivelyActive && _hurtBody is not null && !IsInvulnerable;

    /// <summary>
    /// Hit Stop中かを取得する。
    /// </summary>
    protected bool IsInHitStop => _hitStopRemaining > 0.0f;
    /// <summary>
    /// 攻撃時間窓のDamageへ掛ける倍率を取得する。派生側が属性などで変える。
    /// </summary>
    protected virtual float OutgoingDamageScale => 1.0f;
    /// <summary>
    /// 攻撃時間窓のHit Stopへ掛ける倍率を取得する。派生側が溜め攻撃などで変える。
    /// </summary>
    protected virtual float OutgoingHitStopScale => 1.0f;
    /// <summary>
    /// 攻撃時間窓の怯み秒数へ掛ける倍率を取得する。派生側が溜め攻撃などで変える。
    /// </summary>
    protected virtual float OutgoingStaggerScale => 1.0f;
    /// <summary>
    /// 派生Characterが決める無敵状態を取得する。
    /// </summary>
    protected abstract bool IsInvulnerable { get; }

    /// <summary>
    /// 設定の取得元を診断用に取得する。
    /// </summary>
    internal string ProfilePath => profile;
    /// <summary>
    /// 死亡・無効化・破棄されていない戦闘対象かを取得する。
    /// </summary>
    internal bool IsCombatActive => IsRuntimeReady && IsAlive && IsEffectivelyActive;
    /// <summary>
    /// HP部品を取得する。
    /// </summary>
    internal CharacterHealth Health => _health ?? throw new InvalidOperationException("Character has not started.");
    /// <summary>
    /// 移動部品を取得する。
    /// </summary>
    internal CharacterMotor Motor => _motor ?? throw new InvalidOperationException("Character has not started.");
    /// <summary>
    /// Profileから読んだ共通の調整値を取得する。
    /// </summary>
    internal CharacterSettings Settings => _settings ?? throw new InvalidOperationException("Character has not started.");

    /// <summary>
    /// 無効・死亡したActorをフォーカスから外す。
    /// </summary>
    bool IFocusTarget.CanFocus => IsAlive && IsEffectivelyActive;
    /// <summary>
    /// Rendererの種類に依存しないフォーカス対象を取得する。
    /// </summary>
    ModelRenderer? IFocusTarget.FocusRenderer => _focusRenderer;

    /// <summary>
    /// HPと移動部品を作り、Scene内の攻撃・被弾Colliderを解決する。
    /// </summary>
    public override void Start() {

        CombatRegistry.For(Scene).Add(this);
        _focusRenderer = GameObject.GetComponent<ModelRenderer>();
        if (string.IsNullOrWhiteSpace(profile) || (hurtbox is not null && ReferenceEquals(hurtbox, hitbox))) {

            throw new InvalidDataException($"{GameObject.Name}: Character profile or colliders are invalid.");

        }

        // 調整値はProfile JSONから読み、派生Characterが自分専用の項目も同じ読み込みで解決する。
        _settings = LoadSettings(profile);
        _settings.Validate(profile);
        _worldTime = Scene.GetComponents<WorldTime>().FirstOrDefault();
        // 同じGameObjectにRaycastがあれば足元の地面探しに使い、なければ重力を使わない。
        Raycast? groundRaycast = GameObject.GetComponent<Raycast>();
        Func<Vector3, float, float?>? groundProbe = groundRaycast is null ? null : (origin, distance) => groundRaycast.Cast(origin, -Vector3.UnitY, distance, out RaycastHit hit) ? hit.Position.Y : null;
        _health = new CharacterHealth(_settings.MaximumHealth);
        _motor = new CharacterMotor.Builder().WithTransform(GameObject.Transform).WithModelForwardOffset(_settings.ModelForwardOffset).WithArenaRadius(_settings.ArenaRadius).WithGravity(_settings.Gravity).WithFootOffset(_settings.FootOffset).WithGroundProbe(groundProbe).WithGroundSnapDistance(_settings.GroundSnapDistance).WithProbeStartHeight(_settings.ProbeStartHeight).Build();
        _initialPosition = _motor.Position;
        _initialYaw = _motor.Yaw;
        _hurtBody = ResolveColliderObject(hurtbox, trigger: false, out _hurtCollider);
        _hitBody = ResolveColliderObject(hitbox, trigger: true, out _hitCollider);
        EndHitWindow();

    }
    /// <summary>
    /// 全ComponentのUpdate後に、攻撃・被弾Colliderを最新のCharacter位置へ置く。
    /// </summary>
    public override void PrePhysicsUpdate() {

        SeparateFromOthers();
        Vector3 feet = Position;
        if (hurtbox is not null) {

            hurtbox.Transform.Position = [feet.X, feet.Y + Settings.HurtboxHeight, feet.Z];
            _hurtBody?.PrePhysicsUpdate();

        }

        if (hitbox is not null && _hitCollider is not null) {

            Vector3 hitPosition = feet + Motor.Forward * Settings.HitboxForward + Vector3.UnitY * Settings.HitboxHeight;
            hitbox.Transform.Position = [hitPosition.X, hitPosition.Y, hitPosition.Z];
            hitbox.Transform.Rotation = [0.0f, Motor.Yaw, 0.0f];
            _hitCollider.Enabled = _activeHitWindow is not null && IsAlive;
            // SceneのObject順に依存せず、このFrameの最新位置をKinematic Targetとして渡す。
            _hitBody?.PrePhysicsUpdate();

        }

    }
    /// <summary>
    /// Physics Step後の重なりを読み、攻撃時間窓が有効なら命中を解決する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_activeHitWindow is not TimelineWindow window || _hitBody is null || !IsAlive) {

            return;

        }

        // PhysXのTrigger重なりを使い、同陣営・命中済みの相手はGame側で除外する。
        foreach (Character target in CombatRegistry.For(Scene).Characters) {

            if (ReferenceEquals(target, this) || target.Team == Team || _hitCharacters.Contains(target) || target._hurtBody is null || !_hitBody.IsOverlapping(target._hurtBody)) {

                continue;

            }

            // 重なったのに無敵で受けなかった相手には、同じ時間窓で1回だけ回避されたことを伝える。
            if (!target.CanReceiveDamage) {

                if (target.IsAlive && target.IsEffectivelyActive) {

                    _hitCharacters.Add(target);
                    target.OnAttackEvaded(this);

                }

                continue;

            }

            Vector3 away = target.Position - Position;
            away.Y = 0.0f;
            Vector3 knockbackDirection = away.LengthSquared() > float.Epsilon ? Vector3.Normalize(away) : Motor.Forward;
            float hitStop = window.HitStop * OutgoingHitStopScale;
            DamageInfo damage = new DamageInfo {

                Source = this,
                Damage = ResolveHitDamage(window) * OutgoingDamageScale,
                Knockback = knockbackDirection * window.Knockback,
                HitStop = hitStop,
                Stagger = window.Stagger * OutgoingStaggerScale

            };
            if (target.ReceiveDamage(damage)) {

                _hitCharacters.Add(target);
                ApplyHitStop(hitStop);
                OnHitLanded(target, window);

            }

        }

    }
    /// <summary>
    /// 再戦のためにHP、位置、攻撃状態、派生側の状態を戻す。
    /// </summary>
    public void ResetCharacter() {

        EndHitWindow();
        _hitStopRemaining = 0.0f;
        Health.Reset();
        Motor.Reset(_initialPosition, _initialYaw);
        OnReset();

    }
    /// <summary>
    /// 破棄時に攻撃判定を止める。ColliderのGameObjectの寿命はSceneへ任せる。
    /// </summary>
    public override void OnDestroy() {

        _motor?.ClearPositionHolds();
        CombatRegistry.For(Scene).Remove(this);
        EndHitWindow();

    }

    /// <summary>
    /// 攻撃時間窓の基準Damageを求める。派生側はProfileから解決できる。
    /// </summary>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    /// <returns>倍率を掛ける前の基準Damage</returns>
    protected virtual float ResolveHitDamage(TimelineWindow window) {

        if (!string.IsNullOrEmpty(window.DamageKey)) {

            throw new InvalidDataException($"This character does not resolve damageKey: {window.DamageKey}");

        }

        return window.Damage;

    }
    /// <summary>
    /// Hit Stopの残り時間を消費し、このFrameに行動を進める秒数を返す。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Hit Stop中は0、それ以外は経過秒数</returns>
    protected float ConsumeHitStop(float deltaSeconds) {

        if (_hitStopRemaining <= 0.0f) {

            return deltaSeconds;

        }

        _hitStopRemaining -= deltaSeconds;
        if (_hitStopRemaining <= 0.0f) {

            _hitStopRemaining = 0.0f;
            OnHitStopChanged(false);

        }

        return 0.0f;

    }
    /// <summary>
    /// 攻撃判定を有効にする。異なる時間窓へ切り替わった時は命中履歴を消す。
    /// </summary>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    protected void SetHitWindow(TimelineWindow? window) {

        if (ReferenceEquals(window, _activeHitWindow)) {

            return;

        }

        _activeHitWindow = window;
        _hitCharacters.Clear();

    }
    /// <summary>
    /// 攻撃判定を無効にし、命中履歴を消す。
    /// </summary>
    protected void EndHitWindow() {

        SetHitWindow(null);
        if (_hitCollider is not null) {

            _hitCollider.Enabled = false;

        }

    }
    /// <summary>
    /// Profile JSONを読み、共通の調整値を返す。派生Characterは自分専用の項目も同時に読んで保持する。
    /// </summary>
    /// <param name = "profilePath">読み込むCharacter ProfileのAsset Path</param>
    /// <returns>共通の調整値</returns>
    protected abstract CharacterSettings LoadSettings(string profilePath);
    /// <summary>
    /// 被弾時の状態遷移を派生側へ任せる。
    /// </summary>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    protected abstract void OnDamaged(DamageInfo damage);
    /// <summary>
    /// 自分の攻撃が命中した時の演出を派生側へ任せる。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    protected virtual void OnHitLanded(Character target, TimelineWindow window) {

    }
    /// <summary>
    /// 攻撃判定に重なったが無敵で受けなかったことを派生側へ通知する。回避の成功判定に使う。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    protected virtual void OnAttackEvaded(Character attacker) {

    }
    /// <summary>
    /// Hit Stopの開始・終了を派生側へ通知する。Animationの停止と再開に使う。
    /// </summary>
    /// <param name = "stopped">HitStopで行動を止めるか</param>
    protected virtual void OnHitStopChanged(bool stopped) {

    }
    /// <summary>
    /// 再戦時の固有状態の初期化を派生側へ任せる。
    /// </summary>
    protected abstract void OnReset();
    /// <summary>
    /// 無効化したCharacterの位置拘束をその場で失効させる。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _motor?.ClearPositionHolds();

        }

    }

    /// <summary>
    /// 共通のDamage契約でHPを減らし、派生側へ被弾を通知する。
    /// </summary>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    /// <returns>Damageを受けた場合はtrue</returns>
    internal bool ReceiveDamage(DamageInfo damage) {

        if (!float.IsFinite(damage.Damage) || damage.Damage < 0.0f || !float.IsFinite(damage.HitStop) || !float.IsFinite(damage.Knockback.X) || !float.IsFinite(damage.Knockback.Z)) {

            throw new ArgumentOutOfRangeException(nameof(damage));

        }

        if (!CanReceiveDamage || damage.Source.Team == Team) {

            return false;

        }

        if (!KeepHealth) {

            Health.ApplyDamage(damage.Damage);

        }

        ApplyHitStop(damage.HitStop);
        if (!IsAlive) {

            _motor?.ClearPositionHolds();

        }

        OnDamaged(damage);
        return true;

    }
    /// <summary>
    /// 最新のCharacter位置にある被弾形状へ、爪のFrame間の線分が触れるかを判定する。
    /// </summary>
    /// <param name = "from">掃引区間の始点のWorld座標</param>
    /// <param name = "to">掃引区間の終点のWorld座標</param>
    /// <param name = "radius">掃引する球の半径</param>
    /// <param name = "fraction">区間内で最初に交差した割合の出力先</param>
    /// <returns>有効な被弾形状へ接触した場合はtrue</returns>
    internal bool TryIntersectHurtbox(Vector3 from, Vector3 to, float radius, out float fraction) {

        fraction = 0.0f;
        if (!IsAlive || !IsEffectivelyActive || _hurtBody is null || _hurtCollider is null || hurtbox is null || !_hurtCollider.Enabled || !hurtbox.Active || _hurtCollider.DisableCollision) {

            return false;

        }

        // PrePhysicsUpdate前でも位置を古いTransformから読まず、現在の足元とProfileから中心を求める。
        Vector3 center = Position + Vector3.UnitY * Settings.HurtboxHeight;
        float[] rotation = hurtbox.Transform.Rotation;
        Quaternion inverse = Quaternion.Conjugate(Quaternion.CreateFromYawPitchRoll(rotation[1] * MathF.PI / 180.0f, rotation[0] * MathF.PI / 180.0f, rotation[2] * MathF.PI / 180.0f));
        Vector3 localFrom = Vector3.Transform(from - center, inverse);
        Vector3 localTo = Vector3.Transform(to - center, inverse);
        float[] size = _hurtCollider.Size;
        float[] scale = hurtbox.Transform.Scale;
        Vector3 scaled = new(MathF.Abs(size[0] * scale[0]), MathF.Abs(size[1] * scale[1]), MathF.Abs(size[2] * scale[2]));
        return _hurtCollider is BoxCollider ? CombatSweepGeometry.Box(localFrom, localTo, scaled * 0.5f + new Vector3(radius), out fraction) : CombatSweepGeometry.Capsule(localFrom, localTo, MathF.Min(scaled.X, scaled.Z) * 0.5f + radius, scaled.Y * 0.5f, out fraction);

    }

    /// <summary>
    /// 生きている他のCharacterと体の半径が重なっていれば、重なりの BodyPushRatio 倍だけ離れる。 両方のCharacterが同じ処理をするため、0.5なら合わせて重なりの分だけ離れる。
    /// </summary>
    private void SeparateFromOthers() {

        if (Settings.BodyRadius <= 0.0f || !IsAlive) {

            return;

        }

        foreach (Character other in CombatRegistry.For(Scene).Characters) {

            if (ReferenceEquals(other, this) || other.Settings.BodyRadius <= 0.0f || !other.IsAlive || !other.IsRuntimeReady) {

                continue;

            }

            Vector3 away = Position - other.Position;
            away.Y = 0.0f;
            float minimum = Settings.BodyRadius + other.Settings.BodyRadius;
            float distance = away.Length();
            if (distance >= minimum) {

                continue;

            }

            Vector3 direction = distance > 0.001f ? away / distance : -Motor.Forward;
            Motor.MoveHorizontal(direction * (minimum - distance) * Settings.BodyPushRatio);

        }

    }
    /// <summary>
    /// Hit Stopを開始する。すでに止まっている場合は長い方を残す。
    /// </summary>
    /// <param name = "seconds">継続する時間の秒数</param>
    private void ApplyHitStop(float seconds) {

        if (seconds <= 0.0f) {

            return;

        }

        bool wasStopped = _hitStopRemaining > 0.0f;
        _hitStopRemaining = Math.Max(_hitStopRemaining, seconds);
        if (!wasStopped) {

            OnHitStopChanged(true);

        }

    }
    /// <summary>
    /// 攻撃・被弾ColliderのGameObjectを検証し、Rigidbodyを取得する。
    /// </summary>
    /// <param name = "colliderObject">当たり判定を所有するGameObject</param>
    /// <param name = "trigger">判定を通知だけのTriggerとして扱うか</param>
    /// <param name = "collider">同期するPhysics Collider</param>
    /// <returns>取得したRigidbody。GameObjectがnullならnull</returns>
    private Rigidbody? ResolveColliderObject(GameObject? colliderObject, bool trigger, out PhysicsCollider? collider) {

        collider = null;
        if (colliderObject is null) {

            return null;

        }

        // ColliderはCharacter本体とは別のGameObjectに置き、Kinematicで毎Frame位置を渡す。
        collider = colliderObject.GetComponent<PhysicsCollider>();
        Rigidbody? body = colliderObject.GetComponent<Rigidbody>();
        if (collider is null || body is null || collider.IsTrigger != trigger || body.BodyType != PhysicsBodyType.Kinematic || ReferenceEquals(colliderObject, GameObject) || !ReferenceEquals(colliderObject.Scene, Scene)) {

            throw new InvalidDataException($"{GameObject.Name}: {colliderObject.Name} needs a {(trigger ? "trigger" : "solid")} collider and a kinematic rigidbody on a separate object.");

        }

        return body;

    }

}
