using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using System.Numerics;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Collider設定からGameplay PhysX Bodyを所有し、Kinematic入力とDynamic結果を同期する。
/// </summary>
[SceneComponent("Rigidbody")]
public sealed class Rigidbody : Component {

    /// <summary>
    /// Rigidbody生成時から固定するBody Typeを保持する。
    /// </summary>
    [SerializeField]
    private PhysicsBodyType bodyType = PhysicsBodyType.Static;
    /// <summary>
    /// Physics BodyのDensityを保持する。
    /// </summary>
    [SerializeField]
    private float density = 1.0f;
    /// <summary>
    /// Gravity Scaleを保持する。
    /// </summary>
    [SerializeField]
    private float gravityScale = 1.0f;
    /// <summary>
    /// Linear Dampingを保持する。
    /// </summary>
    [SerializeField]
    private float linearDamping = 0.05f;
    /// <summary>
    /// Angular Dampingを保持する。
    /// </summary>
    [SerializeField]
    private float angularDamping = 0.05f;
    /// <summary>
    /// Gravityを無効化するかを保持する。
    /// </summary>
    [SerializeField]
    private bool disableGravity = false;
    /// <summary>
    /// Speculative CCDを有効化するかを保持する。
    /// </summary>
    [SerializeField]
    private bool speculativeCcd = false;
    /// <summary>
    /// Solver Position Iteration数を保持する。
    /// </summary>
    [SerializeField]
    private uint solverPositionIterations = 4;
    /// <summary>
    /// Solver Velocity Iteration数を保持する。
    /// </summary>
    [SerializeField]
    private uint solverVelocityIterations = 1;
    /// <summary>
    /// Maximum Depenetration Velocityを保持する。
    /// </summary>
    [SerializeField]
    private float maximumDepenetrationVelocity = 0.0f;

    /// <summary>
    /// Native Bodyを保持する。
    /// </summary>
    private NativePhysicsBody? _nativeBody;
    /// <summary>
    /// Nativeの命中結果からこのGameObjectを引く識別番号を保持する。
    /// </summary>
    private ulong ownerId;
    /// <summary>
    /// 最後にNativeへ反映したPhysics Body Dataを保持する。
    /// </summary>
    private CorePhysicsBodyData _lastNativeData;
    /// <summary>
    /// 最後にNativeへ反映したPhysics Body Dataが存在するかを保持する。
    /// </summary>
    private bool _hasLastNativeData;

    /// <summary>
    /// Game側のCharacter契約検証へ固定Body Typeを返す。
    /// </summary>
    internal PhysicsBodyType BodyType => bodyType;
    /// <summary>
    /// Trigger Resourceから同じPhysX Bodyを問い合わせる。
    /// </summary>
    internal NativePhysicsBody NativeBody => RequireNativeBody();

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        PhysicsCollider collider = RequireCollider();
        collider.ValidateSettings();
        ValidateSettings();
        ownerId = Context.PhysicsBodies.Register(GameObject);
        CorePhysicsBodyData data;
        try {

            data = CreateNativeData(collider);
            _nativeBody = Core.CreatePhysicsBody(GameObject.Transform, data);

        }
        catch {

            Context.PhysicsBodies.Remove(ownerId);
            ownerId = 0;
            throw;

        }
        _lastNativeData = data;
        _hasLastNativeData = true;

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_nativeBody is null) {

            return;

        }

        RefreshColliderSettings();

    }
    /// <summary>
    /// Physics Stepより前にKinematic Targetを最新Transformへ同期する。
    /// </summary>
    public override void PrePhysicsUpdate() {

        if (_nativeBody is not null && bodyType == PhysicsBodyType.Kinematic) {

            _nativeBody.SetKinematicTarget(GameObject.Transform);

        }

    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_nativeBody is not null && bodyType == PhysicsBodyType.Dynamic) {

            // Core.Update内のPhysX Simulation後、このFrameのPoseをManaged Transformへ戻す。
            _nativeBody.CopyTransformTo(GameObject.Transform);

        }

    }
    /// <summary>
    /// Rigidbodyを指定Transformへ即時移動し、Dynamic BodyではSimulation状態もResetする。
    /// </summary>
    public void Teleport() {

        NativePhysicsBody body = RequireNativeBody();
        if (bodyType == PhysicsBodyType.Dynamic) {

            body.ResetDynamic(GameObject.Transform);

        }
        else {

            body.SetTransform(GameObject.Transform);

        }

    }
    /// <summary>
    /// Overlappingかどうかを確認する。
    /// </summary>
    /// <param name = "other">重なりを判定する相手Rigidbody</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsOverlapping(Rigidbody other) {

        ArgumentValidation.NotNull(other);
        return RequireNativeBody().IsTriggerOverlapping(other.RequireNativeBody());

    }
    /// <summary>
    /// Linear Velocityを設定する。
    /// </summary>
    /// <param name = "velocity">PhysicsまたはAudioへ適用する速度</param>
    public void SetLinearVelocity(Vector3 velocity) {

        RequireDynamicBody().SetLinearVelocity(velocity);

    }
    /// <summary>
    /// Linear Velocityを取得する。
    /// </summary>
    /// <returns>現在状態から求めたベクトル値を返す。</returns>
    public Vector3 GetLinearVelocity() => RequireDynamicBody().GetLinearVelocity();
    /// <summary>
    /// Impulseを追加する。
    /// </summary>
    /// <param name = "impulse">Dynamic Bodyへ加えるImpulse</param>
    public void AddImpulse(Vector3 impulse) {

        RequireDynamicBody().AddImpulse(impulse);

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        try {

            _nativeBody?.Dispose();

        }
        finally {

            _nativeBody = null;
            if (ownerId != 0) {

                Context.PhysicsBodies.Remove(ownerId);
                ownerId = 0;

            }

        }
        _hasLastNativeData = false;

    }

    /// <summary>
    /// Component無効化またはGameObject非Active時にPhysics参加を止め、再有効化時に復帰する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        _nativeBody?.SetEnabled(active);

    }

    /// <summary>
    /// ColliderのRuntime設定を現在のNative Physics Bodyへ同期する。
    /// </summary>
    internal void RefreshColliderSettings() {

        // Rigidbody開始前はStart時の初期Data生成へ任せる。
        if (_nativeBody is null) {

            return;

        }

        PhysicsCollider collider = RequireCollider();
        collider.ValidateSettings();
        ValidateSettings();
        CorePhysicsBodyData data = CreateNativeData(collider);
        if (!_hasLastNativeData || !NativeDataEquals(_lastNativeData, data)) {

            _nativeBody.SetData(data);
            _lastNativeData = data;
            _hasLastNativeData = true;

        }

    }

    /// <summary>
    /// Component一覧を直接確認し、同じObjectにある唯一のColliderを取得する。
    /// </summary>
    /// <returns>設定を同期するCollider</returns>
    private PhysicsCollider RequireCollider() {

        PhysicsCollider? found = null;
        IReadOnlyList<Component> components = GameObject.Components;
        for (int index = 0; index < components.Count; ++index) {

            if (components[index] is not PhysicsCollider collider) {

                continue;

            }
            if (found is not null) {

                throw new InvalidOperationException("RigidbodyにはPhysicsColliderを一つだけ付けてください。");

            }
            found = collider;

        }
        return found ?? throw new InvalidOperationException("RigidbodyにはPhysicsColliderを一つだけ付けてください。");

    }
    /// <summary>
    /// 現在のRigidbodyとCollider設定からNative Physics Body Dataを生成する。
    /// </summary>
    /// <param name = "collider">同一GameObjectへ設定されているCollider</param>
    /// <returns>Nativeへ渡すPhysics Body Data</returns>
    private CorePhysicsBodyData CreateNativeData(PhysicsCollider collider) {

        CorePhysicsBodyData data = new() {

            bodyType = bodyType switch {

                PhysicsBodyType.Static => CorePhysicsBodyType.CorePhysicsBodyType_Static,
                PhysicsBodyType.Dynamic => CorePhysicsBodyType.CorePhysicsBodyType_Dynamic,
                PhysicsBodyType.Kinematic => CorePhysicsBodyType.CorePhysicsBodyType_Kinematic,
                _ => throw new ArgumentOutOfRangeException("BodyType", "指定された値が許容範囲外です。")},
            shapeType = collider.ShapeType,
            density = density,
            gravityScale = gravityScale,
            linearDamping = linearDamping,
            angularDamping = angularDamping,
            staticFriction = collider.StaticFriction,
            dynamicFriction = collider.DynamicFriction,
            restitution = collider.Restitution,
            isTrigger = collider.IsTrigger ? 1 : 0,
            debugDraw = collider.DebugDraw ? 1 : 0,
            disableGravity = disableGravity ? 1 : 0,
            disableCollision = collider.DisableCollision || !collider.Enabled ? 1 : 0,
            enableSpeculativeCcd = speculativeCcd ? 1 : 0,
            solverPositionIterations = solverPositionIterations,
            solverVelocityIterations = solverVelocityIterations,
            maximumDepenetrationVelocity = maximumDepenetrationVelocity,
            collisionLayer = collider.CollisionLayer,
            collisionMask = collider.CollisionMask,
            collisionId = collider.CollisionId,
            ignoredCollisionIds = collider.IgnoredCollisionIds,
            userId = ownerId

        };
        data.size[0] = collider.Size[0];
        data.size[1] = collider.Size[1];
        data.size[2] = collider.Size[2];
        unsafe {

            data.meshAssetPathUtf8 = collider.GetMeshAssetPath();

        }
        return data;

    }
    /// <summary>
    /// 2つのNative Physics Body Dataが同じRuntime設定かを比較する。
    /// </summary>
    /// <param name = "left">比較元Data</param>
    /// <param name = "right">比較先Data</param>
    /// <returns>すべてのRuntime設定が一致する場合はtrue</returns>
    private static bool NativeDataEquals(in CorePhysicsBodyData left,
        in CorePhysicsBodyData right) => left.bodyType == right.bodyType
        && left.shapeType == right.shapeType
        && left.size[0] == right.size[0]
        && left.size[1] == right.size[1]
        && left.size[2] == right.size[2]
        && left.density == right.density
        && left.gravityScale == right.gravityScale
        && left.linearDamping == right.linearDamping
        && left.angularDamping == right.angularDamping
        && left.staticFriction == right.staticFriction
        && left.dynamicFriction == right.dynamicFriction
        && left.restitution == right.restitution
        && left.isTrigger == right.isTrigger
        && left.debugDraw == right.debugDraw
        && left.disableGravity == right.disableGravity
        && left.disableCollision == right.disableCollision
        && left.enableSpeculativeCcd == right.enableSpeculativeCcd
        && left.solverPositionIterations == right.solverPositionIterations
        && left.solverVelocityIterations == right.solverVelocityIterations
        && left.maximumDepenetrationVelocity == right.maximumDepenetrationVelocity
        && left.collisionLayer == right.collisionLayer
        && left.collisionMask == right.collisionMask
        && left.collisionId == right.collisionId
        && left.ignoredCollisionIds == right.ignoredCollisionIds
        && left.userId == right.userId
        && SameMeshAssetPath(left, right);
    /// <summary>
    /// 三角形メッシュの読込元が同じ領域を指しているかを比較する。
    /// </summary>
    /// <param name = "left">比較元Data</param>
    /// <param name = "right">比較先Data</param>
    /// <returns>同じ読込元を指す場合はtrue</returns>
    private static unsafe bool SameMeshAssetPath(in CorePhysicsBodyData left, in CorePhysicsBodyData right) => left.meshAssetPathUtf8 == right.meshAssetPathUtf8;
    /// <summary>
    /// 生成済みNative Physics Bodyを取得し、未生成なら例外にする。
    /// </summary>
    /// <returns>取得したNativeBodyを返す。</returns>
    private NativePhysicsBody RequireNativeBody() => _nativeBody ?? throw new InvalidOperationException("Rigidbodyは開始されていません。");
    /// <summary>
    /// Dynamic Rigidbodyであることを確認してNative Bodyを取得する。
    /// </summary>
    /// <returns>取得したDynamicBodyを返す。</returns>
    private NativePhysicsBody RequireDynamicBody() {

        if (bodyType != PhysicsBodyType.Dynamic) {

            throw new InvalidOperationException("速度の設定と衝撃の適用にはDynamicのRigidbodyが必要です。");

        }

        return RequireNativeBody();

    }
    /// <summary>
    /// Settingsの設定値を検証する。
    /// </summary>
    private void ValidateSettings() {

        SettingsValidation.Require(float.IsFinite(density) && float.IsFinite(gravityScale) && float.IsFinite(linearDamping) && float.IsFinite(angularDamping) && float.IsFinite(maximumDepenetrationVelocity),
            "Rigidbody", "各要素に有限値を指定してください。");
        SettingsValidation.Number(gravityScale, "Rigidbody.gravityScale", 0.0f);
        SettingsValidation.Number(linearDamping, "Rigidbody.linearDamping", 0.0f);
        SettingsValidation.Number(angularDamping, "Rigidbody.angularDamping", 0.0f);
        SettingsValidation.Number(maximumDepenetrationVelocity, "Rigidbody.maximumDepenetrationVelocity", 0.0f);
        SettingsValidation.Require(solverPositionIterations != 0, "Rigidbody.solverPositionIterations", "0以外を指定してください。");
        SettingsValidation.Require(solverVelocityIterations != 0, "Rigidbody.solverVelocityIterations", "0以外を指定してください。");
        SettingsValidation.Require(bodyType != PhysicsBodyType.Dynamic || density > 0.0f, "Rigidbody.density",
            "Dynamicの物体の密度には正の値を指定してください。");

    }

}
