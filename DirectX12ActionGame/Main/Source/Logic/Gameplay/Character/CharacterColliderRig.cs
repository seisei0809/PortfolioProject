using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Characterの被弾形状と攻撃Triggerを、GameObject・Rigidbody・Colliderの組として保持し、位置と有効状態を同期する。
/// </summary>
internal sealed class CharacterColliderRig {

    /// <summary>
    /// 所有するCharacterのGameObjectを保持する。Sceneの確認と名前の診断に使う。
    /// </summary>
    private readonly GameObject _owner;
    /// <summary>
    /// 被弾Colliderを持つGameObjectを保持する。nullなら被弾しない。
    /// </summary>
    private readonly GameObject? _hurtbox;
    /// <summary>
    /// 攻撃用Triggerを持つGameObjectを保持する。nullなら攻撃判定を持たない。
    /// </summary>
    private readonly GameObject? _hitbox;
    /// <summary>
    /// 被弾形状のColliderを保持する。距離計算の形状にも使う。
    /// </summary>
    private PhysicsCollider? _hurtCollider;
    /// <summary>
    /// 被弾ColliderのRigidbodyを保持する。
    /// </summary>
    private Rigidbody? _hurtBody;
    /// <summary>
    /// 攻撃TriggerのCollider有効状態を切り替えるComponentを保持する。
    /// </summary>
    private PhysicsCollider? _hitCollider;
    /// <summary>
    /// 攻撃TriggerのRigidbodyを保持する。
    /// </summary>
    private Rigidbody? _hitBody;

    /// <summary>
    /// 被弾ColliderのRigidbodyを取得する。被弾しないCharacterならnull。
    /// </summary>
    internal Rigidbody? HurtBody => _hurtBody;
    /// <summary>
    /// 攻撃TriggerのRigidbodyを取得する。攻撃判定を持たないCharacterならnull。
    /// </summary>
    internal Rigidbody? HitBody => _hitBody;
    /// <summary>
    /// 所有者と、被弾・攻撃のGameObjectを受け取って保持する。
    /// </summary>
    /// <param name = "owner">所有するCharacterのGameObject</param>
    /// <param name = "hurtbox">被弾Colliderを持つGameObject。nullなら被弾しない</param>
    /// <param name = "hitbox">攻撃用Triggerを持つGameObject。nullなら攻撃判定を持たない</param>
    internal CharacterColliderRig(GameObject owner, GameObject? hurtbox, GameObject? hitbox) {

        _owner = owner;
        _hurtbox = hurtbox;
        _hitbox = hitbox;

    }
    /// <summary>
    /// 被弾・攻撃のColliderとRigidbodyを取得し、種類と配置を検証する。
    /// </summary>
    internal void Resolve() {

        _hurtBody = ResolveColliderObject(_hurtbox, trigger: false, out _hurtCollider);
        // 被弾形状は距離計算で種類を見るため、対応する形状だけを許す。
        if (_hurtCollider is not null && _hurtCollider is not (BoxCollider or CapsuleCollider or CylinderCollider)) {

            throw new InvalidDataException($"{_owner.Name}: 被弾判定で使えるのはBoxCollider、CapsuleCollider、CylinderColliderだけです。");

        }

        _hitBody = ResolveColliderObject(_hitbox, trigger: true, out _hitCollider);

    }
    /// <summary>
    /// 固定Stepを待たず、Query用に被弾Bodyを最新の足元へ同期する。
    /// </summary>
    /// <param name = "feet">Characterの足元のWorld座標</param>
    /// <param name = "hurtboxHeight">足元から被弾形状の中心までの高さ</param>
    /// <returns>被弾Body。被弾しない・無効な時はnull</returns>
    internal Rigidbody? SyncHurtBody(Vector3 feet, float hurtboxHeight) {

        if (_hurtCollider is null || !_hurtCollider.Enabled || _hurtCollider.DisableCollision || _hurtbox is null || !_hurtbox.Active) {

            return null;

        }

        if (_hurtbox is not null && _hurtBody is not null) {

            _hurtbox.Transform.Position = [feet.X, feet.Y + hurtboxHeight, feet.Z];
            _hurtBody.PrePhysicsUpdate();

        }

        return _hurtBody;

    }
    /// <summary>
    /// 被弾GameObjectを足元の上の位置へ置き、Kinematic Bodyへ渡す。
    /// </summary>
    /// <param name = "feet">Characterの足元のWorld座標</param>
    /// <param name = "hurtboxHeight">足元から被弾形状の中心までの高さ</param>
    internal void PlaceHurtbox(Vector3 feet, float hurtboxHeight) {

        if (_hurtbox is null) {

            return;

        }

        _hurtbox.Transform.Position = [feet.X, feet.Y + hurtboxHeight, feet.Z];
        _hurtBody?.PrePhysicsUpdate();

    }
    /// <summary>
    /// 最新の足元と被弾形状から上下の範囲を求める。別Objectの同期順に依存せず、Capsuleの両端も含める。
    /// </summary>
    /// <param name="feet">Characterの論理足元位置</param>
    /// <param name="hurtboxHeight">足元から被弾形状の中心までの高さ</param>
    /// <returns>World空間の下端と上端。被弾形状がなければnull。</returns>
    internal (float Minimum, float Maximum)? VerticalRange(Vector3 feet, float hurtboxHeight) {

        if (_hurtbox is null || _hurtCollider is null) {

            return null;

        }

        float[] size = _hurtCollider.Size;
        float[] scale = _hurtbox.Transform.Scale;
        Vector3 half = new(MathF.Abs(size[0] * scale[0]) * 0.5f,
            MathF.Abs(size[1] * scale[1]) * 0.5f, MathF.Abs(size[2] * scale[2]) * 0.5f);
        float[] angles = _hurtbox.Transform.Rotation;
        Matrix4x4 rotation = Matrix4x4.CreateFromYawPitchRoll(GameMath.DegreesToRadians(angles[1]),
            GameMath.DegreesToRadians(angles[0]), GameMath.DegreesToRadians(angles[2]));
        float extent;
        if (_hurtCollider is BoxCollider) {

            extent = MathF.Abs(rotation.M12) * half.X + MathF.Abs(rotation.M22) * half.Y
                + MathF.Abs(rotation.M32) * half.Z;

        }
        else {

            float axisY = Math.Clamp(MathF.Abs(rotation.M22), 0.0f, 1.0f);
            float radius = MathF.Min(half.X, half.Z);
            extent = half.Y * axisY + (_hurtCollider is CapsuleCollider ? radius
                : radius * MathF.Sqrt(MathF.Max(0.0f, 1.0f - axisY * axisY)));

        }

        float center = feet.Y + hurtboxHeight;
        return (center - extent, center + extent);

    }
    /// <summary>
    /// 攻撃TriggerのGameObjectを指定位置・向きへ置き、有効状態を切り替える。攻撃判定を持たないならなにもしない。
    /// </summary>
    /// <param name = "hitPosition">攻撃Triggerの中心位置</param>
    /// <param name = "yaw">攻撃Triggerの向き（degree）</param>
    /// <param name = "enabled">このFrameで攻撃判定を有効にするか</param>
    internal void PlaceHitbox(Vector3 hitPosition, float yaw, bool enabled) {

        if (_hitbox is null || _hitCollider is null) {

            return;

        }

        _hitbox.Transform.Position = [hitPosition.X, hitPosition.Y, hitPosition.Z];
        _hitbox.Transform.Rotation = [0.0f, yaw, 0.0f];
        _hitCollider.Enabled = enabled;
        // SceneのObject順に依存せず、このFrameの最新位置をKinematic Targetとして渡す。
        _hitBody?.PrePhysicsUpdate();

    }
    /// <summary>
    /// 攻撃Triggerを無効にする。
    /// </summary>
    internal void DisableHit() {

        if (_hitCollider is not null) {

            _hitCollider.Enabled = false;

        }

    }
    /// <summary>
    /// 指定した点から被弾形状の最寄り点までの3次元距離を求める。高さの差も距離に含める。被弾形状がなければnull。
    /// </summary>
    /// <param name = "point">距離を測るWorld座標</param>
    /// <param name = "center">被弾形状の中心のWorld座標</param>
    /// <returns>被弾形状の表面までの距離。形状の内側なら0。被弾形状がなければnull</returns>
    internal float? DistanceToHurtShape(Vector3 point, Vector3 center) {

        if (_hurtCollider is null || _hurtbox is null) {

            return null;

        }

        // 形状の局所空間で最寄り点を探すため、被弾GameObjectの回転を打ち消して点を戻す。
        float[] rotation = _hurtbox.Transform.Rotation;
        Quaternion inverse = Quaternion.Conjugate(Quaternion.CreateFromYawPitchRoll(GameMath.DegreesToRadians(rotation[1]),
            GameMath.DegreesToRadians(rotation[0]), GameMath.DegreesToRadians(rotation[2])));
        Vector3 local = Vector3.Transform(point - center, inverse);
        float[] size = _hurtCollider.Size;
        float[] scale = _hurtbox.Transform.Scale;
        Vector3 scaled = new(MathF.Abs(size[0] * scale[0]), MathF.Abs(size[1] * scale[1]), MathF.Abs(size[2] * scale[2]));
        return DistanceToShape(_hurtCollider, local, scaled);

    }

    /// <summary>
    /// 被弾形状の種類ごとに、局所座標の点から形状までの距離を求める。新しい形状を足す時はここへ分岐を追加する。
    /// </summary>
    /// <param name = "shape">被弾形状のCollider</param>
    /// <param name = "local">形状の中心を原点とする局所座標の点</param>
    /// <param name = "scaled">Scaleを掛けた形状の大きさ</param>
    /// <returns>形状の表面までの距離</returns>
    private static float DistanceToShape(PhysicsCollider shape, Vector3 local, Vector3 scaled) => shape switch {

        BoxCollider => BoxDistance(local, scaled),
        _ => CylinderDistance(local, scaled),

    };
    /// <summary>
    /// 箱の表面までの距離を求める。
    /// </summary>
    /// <param name = "local">箱の中心を原点とする局所座標の点</param>
    /// <param name = "scaled">Scaleを掛けた箱の大きさ</param>
    /// <returns>箱の表面までの距離</returns>
    private static float BoxDistance(Vector3 local, Vector3 scaled) {

        Vector3 half = scaled * 0.5f;
        Vector3 nearest = new(Math.Clamp(local.X, -half.X, half.X), Math.Clamp(local.Y, -half.Y, half.Y),
            Math.Clamp(local.Z, -half.Z, half.Z));
        return Vector3.Distance(local, nearest);

    }
    /// <summary>
    /// 円柱（Capsuleも円柱として近似）の表面までの距離を求める。
    /// </summary>
    /// <param name = "local">円柱の中心を原点とする局所座標の点</param>
    /// <param name = "scaled">Scaleを掛けた円柱の大きさ</param>
    /// <returns>円柱の表面までの距離</returns>
    private static float CylinderDistance(Vector3 local, Vector3 scaled) {

        float radius = MathF.Min(scaled.X, scaled.Z) * 0.5f;
        float halfHeight = scaled.Y * 0.5f;
        float horizontal = MathF.Max(MathF.Sqrt(local.X * local.X + local.Z * local.Z) - radius, 0.0f);
        float vertical = MathF.Max(MathF.Abs(local.Y) - halfHeight, 0.0f);
        return MathF.Sqrt(horizontal * horizontal + vertical * vertical);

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
        SettingsValidation.NotNull(collider, $"{_owner.Name}: {colliderObject.Name}", "コライダーを指定してください。");
        SettingsValidation.NotNull(body, $"{_owner.Name}: {colliderObject.Name}", "Rigidbodyを指定してください。");
        SettingsValidation.Require(collider.IsTrigger == trigger, $"{_owner.Name}: {colliderObject.Name}",
            trigger ? "Triggerのコライダーを指定してください。" : "実体のあるコライダーを指定してください。");
        SettingsValidation.Require(body.BodyType == PhysicsBodyType.Kinematic, $"{_owner.Name}: {colliderObject.Name}",
            "KinematicのRigidbodyを指定してください。");
        SettingsValidation.Require(!ReferenceEquals(colliderObject, _owner), $"{_owner.Name}: {colliderObject.Name}",
            "コライダーは別のオブジェクトへ付けてください。");
        SettingsValidation.Require(ReferenceEquals(colliderObject.Scene, _owner.Scene),
            $"{_owner.Name}: {colliderObject.Name}", "コライダーは同じシーン内に置いてください。");

        return body;

    }

}
