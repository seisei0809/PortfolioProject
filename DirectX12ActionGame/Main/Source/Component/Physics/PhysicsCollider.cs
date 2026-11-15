using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Shape Size、Trigger、摩擦、反発、Collision FilterなどCollider共通設定を保持する。
/// </summary>
public abstract class PhysicsCollider : Component {

    /// <summary>
    /// Shape Sizeを保持する。
    /// </summary>
    [SerializeField]
    private float[] size = [1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Triggerとして扱うかを保持する。
    /// </summary>
    [SerializeField]
    private bool isTrigger = false;
    /// <summary>
    /// 全体のPhysics DebugがONの時に表示するかを保持する。既定で表示対象とする。
    /// </summary>
    [SerializeField]
    private bool debugDraw = true;
    /// <summary>
    /// Collisionを無効化するかを保持する。
    /// </summary>
    [SerializeField]
    private bool disableCollision = false;
    /// <summary>
    /// Static Frictionを保持する。
    /// </summary>
    [SerializeField]
    private float staticFriction = 0.5f;
    /// <summary>
    /// Dynamic Frictionを保持する。
    /// </summary>
    [SerializeField]
    private float dynamicFriction = 0.5f;
    /// <summary>
    /// Restitutionを保持する。
    /// </summary>
    [SerializeField]
    private float restitution = 0.1f;
    /// <summary>
    /// Collision Layerを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionLayer = PhysicsCollisionLayers.Default;
    /// <summary>
    /// Collision Maskを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionMask = PhysicsCollisionLayers.All;
    /// <summary>
    /// Collision Idを保持する。
    /// </summary>
    [SerializeField]
    private uint collisionId = 0;
    /// <summary>
    /// 無視するCollision Id bit列を保持する。
    /// </summary>
    [SerializeField]
    private uint ignoredCollisionIds = 0;

    /// <summary>
    /// Sizeを取得する。
    /// </summary>
    internal float[] Size => size;
    /// <summary>
    /// Triggerかどうかを取得する。
    /// </summary>
    internal bool IsTrigger => isTrigger;
    /// <summary>
    /// Debug Drawを取得する。
    /// </summary>
    internal bool DebugDraw => debugDraw;
    /// <summary>
    /// Disable Collisionを取得する。
    /// </summary>
    internal bool DisableCollision => disableCollision;
    /// <summary>
    /// Static Frictionを取得する。
    /// </summary>
    internal float StaticFriction => staticFriction;
    /// <summary>
    /// Dynamic Frictionを取得する。
    /// </summary>
    internal float DynamicFriction => dynamicFriction;
    /// <summary>
    /// Restitutionを取得する。
    /// </summary>
    internal float Restitution => restitution;
    /// <summary>
    /// Collision Layerを取得する。
    /// </summary>
    internal uint CollisionLayer => collisionLayer;
    /// <summary>
    /// Collision Maskを取得する。
    /// </summary>
    internal uint CollisionMask => collisionMask;
    /// <summary>
    /// Collision Idを取得する。
    /// </summary>
    internal uint CollisionId => collisionId;
    /// <summary>
    /// Ignored Collision Idsを取得する。
    /// </summary>
    internal uint IgnoredCollisionIds => ignoredCollisionIds;
    /// <summary>
    /// Shape Typeを取得する。
    /// </summary>
    internal abstract CorePhysicsShapeType ShapeType { get; }

    /// <summary>
    /// Colliderの実効Active状態変更を同一GameObjectのRigidbodyへ即時反映する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active) {

        GameObject.GetComponent<Rigidbody>()?.RefreshColliderSettings();

    }
    /// <summary>
    /// 派生ColliderのShape既定Sizeを設定する。
    /// </summary>
    /// <param name = "defaultSize">既定値として使用する3成分Size</param>
    protected void SetDefaultSize(float[] defaultSize) {

        ArgumentValidation.NotNull(defaultSize);
        size = defaultSize;

    }

    /// <summary>
    /// 三角形メッシュの読込元をNativeへ渡す。三角形メッシュ以外の形状では使わないためnullを返す。
    /// </summary>
    /// <returns>Model設定JSONのUTF-8 Path、または使わない場合はnull</returns>
    internal virtual unsafe sbyte* GetMeshAssetPath() => null;
    /// <summary>
    /// Settingsの設定値を検証する。
    /// </summary>
    internal void ValidateSettings() {

        SettingsValidation.Require(size.Length == 3, "PhysicsCollider.size", "三つの値を指定してください。");
        SettingsValidation.Require(size.All(value => float.IsFinite(value) && value > 0.0f), "PhysicsCollider.size",
            "各要素に正の有限値を指定してください。");
        SettingsValidation.Number(staticFriction, "PhysicsCollider.staticFriction", 0.0f);
        SettingsValidation.Number(dynamicFriction, "PhysicsCollider.dynamicFriction", 0.0f);
        SettingsValidation.Number(restitution, "PhysicsCollider.restitution", 0.0f, 1.0f);
        SettingsValidation.Require(PhysicsCollisionLayers.IsValid(collisionLayer), "PhysicsCollider.collisionLayer",
            "ゲーム用レイヤーの範囲で指定してください。");
        SettingsValidation.Require(PhysicsCollisionLayers.IsValid(collisionMask), "PhysicsCollider.collisionMask",
            "ゲーム用レイヤーの範囲で指定してください。");

    }

}
