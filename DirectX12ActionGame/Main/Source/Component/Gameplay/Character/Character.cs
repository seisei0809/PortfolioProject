using Seisei3DActionGame.Rendering;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HP・移動・被弾判定をまとめる戦闘Actorの基底。入力や攻撃を選ぶ処理は派生クラスが実装する。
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
    /// ロード時に確保した攻撃用Triggerを保持する。
    /// </summary>
    private CombatColliderPool? _combatColliders;
    /// <summary>
    /// 被弾・攻撃のColliderとRigidbodyの組と、その位置の同期を保持する。Start後に作る。
    /// </summary>
    private CharacterColliderRig? _colliders;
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
    /// Hit Stopの残り時間を保持する。
    /// </summary>
    private readonly CharacterHitStop _hitStop = new();
    /// <summary>
    /// 現在有効な攻撃時間窓を保持する。nullなら攻撃判定なし。
    /// </summary>
    private TimelineWindow? _activeHitWindow;
    /// <summary>
    /// 再戦時に戻す位置を保持する。
    /// </summary>
    private Vector3 _initialPosition;
    /// <summary>
    /// 再戦時に戻す論理Yawを保持する。
    /// </summary>
    private float _initialYaw;

    /// <summary>
    /// 陣営番号を取得する。Startより前に他のComponentから読まれても例外にしないよう、Startの前は0を返す。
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
    /// 出現またはリセットから実際に失ったHPの合計を取得する。回復では減らさない。
    /// </summary>
    public float TotalDamageTaken { get; private set; }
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
    public virtual Vector3 AimPoint => Position + Vector3.UnitY * Settings.AimHeight;
    /// <summary>
    /// このCharacterの時間倍率を取得する。WorldTimeが無ければ1。状態・移動・Timeline・Hit Stop・Animationの進みへ掛ける。
    /// </summary>
    public float TimeScale => _worldTime is null ? 1.0f : _worldTime.GetScale(TimeGroup);
    /// <summary>
    /// 行動と所有エフェクトの既定の時間グループを取得する。
    /// </summary>
    internal string TimeGroup => Settings.TimeGroup;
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
    /// 現在Damageを受け付けるかを取得する。
    /// </summary>
    public bool CanReceiveDamage => IsAlive && IsEffectivelyActive && _colliders?.HurtBody is not null && !IsInvulnerable;

    /// <summary>
    /// Hit Stop中かを取得する。
    /// </summary>
    protected bool IsInHitStop => _hitStop.IsStopped;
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
    /// キャラクター同士の押し出しを有効にするかを取得または設定する。
    /// </summary>
    internal bool BodySeparationEnabled { get; set; } = true;
    /// <summary>
    /// 戦闘から一時的に外れているかを取得または設定する。trueの間は攻撃の判定・飛び道具の対象にならず（回避扱いにもならない）、
    /// 他のキャラクターとの押し合いもしない。足場から落ちて呼び直される間などに使う。
    /// </summary>
    internal bool PhasedOut { get; set; }
    /// <summary>
    /// 押し出し判定に使う身体の上下範囲を、最新の論理位置から取得する。
    /// </summary>
    internal (float Minimum, float Maximum)? BodyVerticalRange => _colliders?.VerticalRange(Position, Settings.HurtboxHeight);
    /// <summary>
    /// 設定の取得元を診断用に取得する。
    /// </summary>
    internal string ProfilePath => profile;
    /// <summary>
    /// 音の共通再生先を取得する。
    /// </summary>
    internal Seisei3DActionGame.Audio.SoundPlayer? Sounds => Context.Sounds;
    /// <summary>
    /// 行動が共有する素材の読込口を取得する。
    /// </summary>
    internal Seisei3DActionGame.Assets.AssetManager AssetStore => Assets;

    /// <summary>
    /// 死亡・無効化・破棄されていない戦闘対象かを取得する。
    /// </summary>
    internal bool IsCombatActive => IsRuntimeReady && IsAlive && IsEffectivelyActive && !PhasedOut;
    /// <summary>
    /// 自身に付与されたデバフとその解除所有権を取得する。
    /// </summary>
    internal CharacterDebuffs Debuffs { get; } = new();
    /// <summary>
    /// HP部品を取得する。
    /// </summary>
    internal CharacterHealth Health => _health ?? throw new InvalidOperationException("Characterは開始されていません。");
    /// <summary>
    /// 同じGameObjectにある地形用のRaycastを取得する。なければnull。
    /// </summary>
    internal Raycast? TerrainRaycast { get; private set; }
    /// <summary>
    /// 移動部品を取得する。
    /// </summary>
    internal CharacterMotor Motor => _motor ?? throw new InvalidOperationException("Characterは開始されていません。");
    /// <summary>
    /// 位置の拘束や引き寄せで、自由に移動できない状態かを取得する。跳躍や突進のように移動が前提の行動は、この間は始めない。
    /// </summary>
    internal bool IsMovementRestricted => Debuffs.RestrictsMovement || _motor?.IsMovementRestricted == true;
    /// <summary>
    /// Profileから読んだ共通の調整値を取得する。
    /// </summary>
    internal CharacterSettings Settings => _settings ?? throw new InvalidOperationException("Characterは開始されていません。");
    /// <summary>
    /// 攻撃用Triggerの貸し出し元を取得する。
    /// </summary>
    internal CombatColliderPool CombatColliders => _combatColliders ?? throw new InvalidOperationException("Characterは開始されていません。");

    /// <summary>
    /// 被弾Colliderの同期で使う、被弾Bodyを取得する。被弾しないCharacterや未開始ならnull。
    /// </summary>
    private Rigidbody? HurtBody => _colliders?.HurtBody;

    /// <summary>
    /// 演出の踏み切り・接地を、このCharacterの床材の音で通知する。
    /// </summary>
    internal void PlayFootstep() => GameObject.GetComponent<CharacterFootsteps>()?.PlayStep();

    /// <summary>
    /// HPと移動部品を作り、Scene内の攻撃・被弾Colliderを解決する。
    /// </summary>
    public override void Start() {

        CombatRegistry.For(Scene).Add(this);
        _focusRenderer = GameObject.GetComponent<ModelRenderer>();
        SettingsValidation.Text(profile, $"{GameObject.Name}.profile");
        SettingsValidation.Require(hurtbox is null || !ReferenceEquals(hurtbox, hitbox), $"{GameObject.Name}.colliders",
            "被弾判定と攻撃判定には別のコライダーを指定してください。");

        // 調整値はProfile JSONから読み、派生Characterが自分専用の項目も同じ読み込みで解決する。
        _settings = LoadSettings(profile);
        _settings.Validate(profile);
        _combatColliders = new CombatColliderPool(Core, _settings.CombatColliders);
        _worldTime = Scene.GetComponents<WorldTime>().FirstOrDefault();
        // 同じGameObjectにRaycastがあれば足元の地面探しに使い、なければ重力を使わない。
        Raycast? groundRaycast = GameObject.GetComponent<Raycast>();
        TerrainRaycast = groundRaycast;
        Func<Vector3, float, float?>? groundProbe = groundRaycast is null ? null : (origin,
            distance) => groundRaycast.Cast(origin, -Vector3.UnitY, distance, out RaycastHit hit) ? hit.Position.Y : null;
        _health = new CharacterHealth(_settings.MaximumHealth);
        CharacterCollisionMovement? collisionMovement = groundRaycast is null ? null : new CharacterCollisionMovement(groundRaycast,
            _settings);
        CharacterWallRecovery? wallRecovery = groundRaycast is not null && _settings.RecoverWallPenetration
            ? new CharacterWallRecovery(Core, groundRaycast, _settings) : null;
        _motor = new CharacterMotor.Builder()
            .WithTransform(GameObject.Transform)
            .WithModelForwardOffset(_settings.ModelForwardOffset)
            .WithGravity(_settings.Gravity)
            .WithFootOffset(_settings.FootOffset)
            .WithGroundProbe(groundProbe)
            .WithHorizontalResolver(collisionMovement is null ? null : collisionMovement.Resolve)
            .WithWallRecovery(wallRecovery is null ? null : wallRecovery.Resolve, wallRecovery is null ? null : wallRecovery.Reset)
            .WithGroundSnapDistance(_settings.GroundSnapDistance)
            .WithProbeStartHeight(_settings.ProbeStartHeight)
            .Build();
        _motor.SetFootprint(_settings.FootReach, _settings.StepHeight, _settings.StepSpeed);
        _initialPosition = _motor.Position;
        _initialYaw = _motor.Yaw;
        _colliders = new CharacterColliderRig(GameObject, hurtbox, hitbox);
        _colliders.Resolve();
        EndHitWindow();

    }
    /// <summary>
    /// 全ComponentのUpdate後に、攻撃・被弾Colliderを最新のCharacter位置へ置く。
    /// </summary>
    public override void PrePhysicsUpdate() {

        CharacterBodySeparation.Separate(this);
        if (!Context.SimulationPaused) {

            Motor.RecoverWallPenetration();

        }
        Vector3 feet = Position;
        _colliders?.PlaceHurtbox(feet, Settings.HurtboxHeight);
        Vector3 hitPosition = feet + Motor.Forward * Settings.HitboxForward + Vector3.UnitY * Settings.HitboxHeight;
        _colliders?.PlaceHitbox(hitPosition, Motor.Yaw, _activeHitWindow is not null && IsAlive);

    }
    /// <summary>
    /// Physics Step後の重なりを読み、攻撃時間窓が有効なら命中を解決する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        Debuffs.Tick(deltaSeconds * TimeScale);
        Rigidbody? hitBody = _colliders?.HitBody;
        if (_activeHitWindow is not TimelineWindow window || hitBody is null || !IsAlive) {

            return;

        }

        // PhysXのTrigger重なりを使い、同陣営・命中済みの相手はGame側で除外する。
        foreach (Character target in CombatRegistry.For(Scene).Characters) {

            Rigidbody? targetBody = target.HurtBody;
            if (ReferenceEquals(target,
                this) || target.Team == Team || target.PhasedOut || _hitCharacters.Contains(target) || targetBody is null || !hitBody.IsOverlapping(targetBody)) {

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

            Vector3 knockbackDirection = GameMath.FlatDirection(target.Position - Position, float.Epsilon, Motor.Forward);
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

        GameObject.GetComponent<CharacterAudio>()?.Clear();
        TotalDamageTaken = 0;
        PhasedOut = false;

        ReleaseCombatState();
        EndHitWindow();
        _hitStop.Clear();
        Health.Reset();
        Motor.Reset(_initialPosition, _initialYaw);
        OnReset();

    }
    /// <summary>
    /// 再戦で戻す位置と向きを変える。登場の演出で場所が変わった後の再戦を、演出の後の位置から始める時に使う。
    /// </summary>
    /// <param name="position">戻す論理World位置</param>
    /// <param name="yaw">戻す論理Yaw（度）</param>
    internal void SetRestartPoint(Vector3 position, float yaw) {

        _initialPosition = position;
        _initialYaw = yaw;

    }
    /// <summary>
    /// 破棄時に攻撃判定とデバフを止める。ColliderのGameObjectの寿命はSceneへ任せる。
    /// </summary>
    public override void OnDestroy() {

        Sounds?.StopOwner(this);
        _combatColliders?.Dispose();
        ClearCombatStatus();
        CombatRegistry.For(Scene).Remove(this);
        EndHitWindow();

    }

    /// <summary>
    /// 攻撃時間窓の基準Damageを求める。派生側はProfileから解決できる。
    /// </summary>
    /// <param name="window">Timelineで有効な攻撃判定窓</param>
    /// <returns>倍率を掛ける前の基準Damage</returns>
    protected virtual float ResolveHitDamage(TimelineWindow window) {

        if (!string.IsNullOrEmpty(window.DamageKey)) {

            throw new InvalidDataException($"このキャラクターではdamageKeyを解決できません: {window.DamageKey}");

        }

        return window.Damage;

    }
    /// <summary>
    /// Hit Stopの残り時間を消費し、このFrameに行動を進める秒数を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>Hit Stop中は0、それ以外は経過秒数</returns>
    protected float ConsumeHitStop(float deltaSeconds) {

        float actionDelta = _hitStop.Consume(deltaSeconds, out bool ended);
        if (ended) {

            OnHitStopChanged(false);

        }

        return actionDelta;

    }
    /// <summary>
    /// 攻撃判定を有効にする。異なる時間窓へ切り替わった時は命中履歴を消す。
    /// </summary>
    /// <param name="window">Timelineで有効な攻撃判定窓</param>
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
        _colliders?.DisableHit();

    }
    /// <summary>
    /// Profile JSONを読み、共通の調整値を返す。派生Characterは自分専用の項目も同時に読んで保持する。
    /// </summary>
    /// <param name="profilePath">読み込むCharacter ProfileのAsset Path</param>
    /// <returns>共通の調整値</returns>
    protected abstract CharacterSettings LoadSettings(string profilePath);
    /// <summary>
    /// 受け付けた命中のHP減算を行う。命中通知を残してHPだけ保護する対象は、この処理だけを差し替える。
    /// </summary>
    /// <param name="damage">検証済みの0以上のDamage量</param>
    /// <returns>回復などの後処理を行う前に実際に減ったHP量</returns>
    protected virtual float ApplyHealthDamage(float damage) => Health.ApplyDamage(damage);
    /// <summary>
    /// 被弾時の状態遷移を派生側へ任せる。
    /// </summary>
    /// <param name="damage">受けたDamage情報</param>
    protected abstract void OnDamaged(DamageInfo damage);
    /// <summary>
    /// 自分の攻撃が命中した時の演出を派生側へ任せる。
    /// </summary>
    /// <param name="target">今回の攻撃またはスキルの相手</param>
    /// <param name="window">Timelineで有効な攻撃判定窓</param>
    protected virtual void OnHitLanded(Character target, TimelineWindow window) {

    }
    /// <summary>
    /// 攻撃判定に重なったが無敵で受けなかったことを派生側へ通知する。回避の成功判定に使う。
    /// </summary>
    /// <param name="attacker">攻撃を発生させたCharacter</param>
    protected virtual void OnAttackEvaded(Character attacker) {

    }
    /// <summary>
    /// Hit Stopの開始・終了を派生側へ通知する。Animationの停止と再開に使う。
    /// </summary>
    /// <param name="stopped">HitStopで行動を止めるか</param>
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

            ReleaseCombatState();

        }

    }

    /// <summary>
    /// 固定Stepを待たず、Query用に被弾Bodyを最新の論理位置へ同期する。
    /// </summary>
    /// <returns>被弾Body。被弾しないCharacterならnull</returns>
    internal Rigidbody? SyncHurtBody() => _colliders?.SyncHurtBody(Position, Settings.HurtboxHeight);
    /// <summary>
    /// 攻撃TriggerがこのCharacterの実体に触れているかを調べる。
    /// </summary>
    /// <param name="trigger">攻撃Trigger</param>
    /// <returns>被弾実体と重なっているか</returns>
    internal bool Overlaps(PhysicsTrigger trigger) => IsCombatActive && SyncHurtBody() is Rigidbody body && trigger.Overlaps(body);

    /// <summary>
    /// 無効・死亡したActorをフォーカスから外す。
    /// </summary>
    bool IFocusTarget.CanFocus => IsAlive && IsEffectivelyActive;
    /// <summary>
    /// Rendererの種類に依存しないフォーカス対象を取得する。
    /// </summary>
    ModelRenderer? IFocusTarget.FocusRenderer => _focusRenderer;
    /// <summary>
    /// 共通のDamage契約でHPを減らし、派生側へ被弾を通知する。
    /// </summary>
    /// <param name="damage">受けたDamage情報</param>
    /// <returns>Damageを受けた場合はtrue</returns>
    internal bool ReceiveDamage(DamageInfo damage) {

        if (!float.IsFinite(damage.Damage) || damage.Damage < 0.0f || !float.IsFinite(damage.HitStop) || !float.IsFinite(damage.Knockback.X) || !float.IsFinite(damage.Knockback.Z)) {

            throw new ArgumentOutOfRangeException(nameof(damage), "指定された値が許容範囲外です。");

        }

        if (!CanReceiveDamage || damage.Source.Team == Team) {

            return false;

        }

        // ダメージの無い押し返しでも被弾反応は行い、被弾音だけを省く。
        if (damage.Damage > 0.0f) {

            Sounds?.Play(Settings.DamageSound, AimPoint);

        }
        TotalDamageTaken += ApplyHealthDamage(damage.Damage);

        ApplyHitStop(damage.HitStop);
        if (!IsAlive) {

            ReleaseCombatState();

        }

        OnDamaged(damage);
        return true;

    }
    /// <summary>
    /// 攻撃判定に重なったが無敵で受けなかったことを、このCharacterへ通知する。判定を自前で行う攻撃側が回避の成立を伝えるために使う。
    /// </summary>
    /// <param name="attacker">攻撃を発生させたCharacter</param>
    internal void NotifyAttackEvaded(Character attacker) => OnAttackEvaded(attacker);
    /// <summary>
    /// 落下など攻撃者のいない原因で、無敵や陣営に関係なく残りHPを全て失わせ、通常の死亡処理へ渡す。
    /// </summary>
    /// <returns>この呼出しで死亡した場合はtrue</returns>
    internal bool Kill() {

        if (!IsAlive) {

            return false;

        }

        // 被弾と同じHP減算と死亡時の解放を通し、怯みや吹き飛ばしは発生させない。
        TotalDamageTaken += ApplyHealthDamage(Health.Current);
        if (IsAlive) {

            return false;

        }
        ReleaseCombatState();
        OnDamaged(new DamageInfo() { Source = this, Damage = Health.Maximum, Knockback = Vector3.Zero, HitStop = 0.0f, Flinch = false });
        return true;

    }
    /// <summary>
    /// 落下など攻撃者のいない原因で、無敵や陣営に関係なく指定した量だけHPを減らす。
    /// 0以下になった時だけ通常の死亡処理へ渡し、生き残った時は怯みや吹き飛ばしを起こさない。
    /// </summary>
    /// <param name="amount">減らすHP（0より大きい有限値）</param>
    /// <returns>この呼出しで死亡した場合はtrue</returns>
    internal bool TakeUnattributedDamage(float amount) {

        if (!float.IsFinite(amount) || amount <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(amount), "減らすHPには0より大きい有限値を指定してください。");

        }
        if (!IsAlive) {

            return false;

        }

        // 被弾と同じHP減算を通して累計にも数え、被弾音で減ったことを伝える。
        Sounds?.Play(Settings.DamageSound, AimPoint);
        TotalDamageTaken += ApplyHealthDamage(MathF.Min(amount, Health.Current));
        if (IsAlive) {

            return false;

        }
        ReleaseCombatState();
        OnDamaged(new DamageInfo() { Source = this, Damage = amount, Knockback = Vector3.Zero, HitStop = 0.0f, Flinch = false });
        return true;

    }
    /// <summary>
    /// 生きている間だけ、最大値を上限にHPを戻す。累計の被ダメージは減らさない。
    /// </summary>
    /// <param name="amount">戻すHP（0以上の有限値）</param>
    internal void RecoverHealth(float amount) {

        if (!float.IsFinite(amount) || amount < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(amount), "戻すHPには0以上の有限値を指定してください。");

        }
        if (IsAlive) {

            Health.Set(Health.Current + amount);

        }

    }
    /// <summary>
    /// 指定した点から、このCharacterの被弾形状の最寄り点までの3次元距離を求める。高さの差も距離に含める。形状が使えない時はAimPointまでの距離を返す。
    /// </summary>
    /// <param name="point">距離を測るWorld座標</param>
    /// <returns>被弾形状の表面までの距離。形状の内側なら0</returns>
    internal float DistanceToHurtShape(Vector3 point) {

        Vector3 center = Position + Vector3.UnitY * Settings.HurtboxHeight;
        return _colliders?.DistanceToHurtShape(point, center) ?? Vector3.Distance(point, AimPoint);

    }

    /// <summary>
    /// 死亡・無効化・再戦で、攻撃用Triggerの予約・デバフ・位置拘束をまとめて解放する。
    /// </summary>
    private void ReleaseCombatState() {

        Sounds?.StopOwner(this);

        _combatColliders?.Reset();
        ClearCombatStatus();

    }
    /// <summary>
    /// デバフと位置拘束の所有権を失効させる。Colliderの予約は含まない。
    /// </summary>
    private void ClearCombatStatus() {

        Debuffs.Clear();
        _motor?.ClearPositionHolds();

    }
    /// <summary>
    /// Hit Stopを開始する。止まり始めた時だけ派生側へ通知する。
    /// </summary>
    /// <param name="seconds">継続する時間の秒数</param>
    private void ApplyHitStop(float seconds) {

        if (_hitStop.Apply(seconds)) {

            OnHitStopChanged(true);

        }

    }
    /// <summary>
    /// 演出などから、この相手にHit Stopを掛ける。
    /// </summary>
    /// <param name="seconds">止める秒数</param>
    internal void StartHitStop(float seconds) => ApplyHitStop(seconds);

}
