using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 足場を原点を通る上向きの軸で一定の速さで回し、同じGameObjectのRigidbodyへ向きを反映する。
/// 同じGameObjectにRaycastがあれば、この足場に立っているCharacterを回転と一緒に運ぶ。
/// </summary>
[SceneComponent("RotatingPlatform")]
public sealed class RotatingPlatform : Component {

    /// <summary>
    /// 1秒あたりの回転角度（度）を保持する。正の値は上から見て時計回り。
    /// </summary>
    [SerializeField]
    private float degreesPerSecond = 0.0f;

    /// <summary>
    /// 足元から真下へ調べるRayの始点の高さ（m）を保持する。
    /// </summary>
    private const float FootProbeHeight = 0.5f;
    /// <summary>
    /// 足元から真下へ調べるRayの長さ（m）を保持する。接地の吸着距離より少し長くする。
    /// </summary>
    private const float FootProbeLength = 1.0f;

    /// <summary>
    /// 判定を一緒に回すRigidbodyを保持する。無ければ見た目だけを回す。
    /// </summary>
    private Rigidbody? body;
    /// <summary>
    /// 足元の足場を調べるRaycastを保持する。無ければCharacterを運ばない。
    /// </summary>
    private Raycast? footProbe;
    /// <summary>
    /// 足元のRayがこの足場に当たったかを見分ける当たり判定のIDを保持する。
    /// </summary>
    private uint platformCollisionId;
    /// <summary>
    /// 運ぶ候補のCharacterを保持する。開始時のSceneから一度だけ集める。
    /// </summary>
    private readonly List<Character> riders = [];

    /// <summary>
    /// 1秒あたりの回転角度（度）を取得する。
    /// </summary>
    public float DegreesPerSecond => degreesPerSecond;

    /// <summary>
    /// 設定を検証し、判定を回すRigidbodyと、Characterを運ぶための部品を探す。
    /// </summary>
    public override void Start() {

        SettingsValidation.Finite(degreesPerSecond, "RotatingPlatform.degreesPerSecond");
        body = GameObject.GetComponent<Rigidbody>();
        footProbe = GameObject.GetComponent<Raycast>();
        if (footProbe is null) {

            return;

        }

        // 自分の当たり判定を見分けるため、他の足場と重ならないIDを必須にする。
        PhysicsCollider collider = GameObject.GetComponent<PhysicsCollider>()
            ?? throw new InvalidDataException("Characterを運ぶRotatingPlatformには同じGameObjectにColliderが必要です。");
        SettingsValidation.Require(collider.CollisionId != 0, "RotatingPlatform", "Characterを運ぶ足場のColliderには0以外のcollisionIdを指定してください。");
        platformCollisionId = collider.CollisionId;
        riders.AddRange(Scene.GetComponents<Character>());

    }
    /// <summary>
    /// Sceneの時間で向きを進め、判定の位置と向きを見た目に合わせてから、立っているCharacterを運ぶ。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの時間倍率と停止を反映した経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (deltaSeconds <= 0.0f || degreesPerSecond == 0.0f) {

            return;

        }

        // 角度は0〜360度の範囲へ戻し、長時間の回転でも誤差を増やさない。
        float delta = degreesPerSecond * deltaSeconds;
        float[] rotation = GameObject.Transform.Rotation;
        float yaw = (rotation[1] + delta) % 360.0f;
        GameObject.Transform.Rotation = [rotation[0], yaw < 0.0f ? yaw + 360.0f : yaw, rotation[2]];
        body?.Teleport();
        CarryRiders(delta, deltaSeconds);

    }

    /// <summary>
    /// 足元のRayがこの足場に当たった接地中のCharacterを、回転の中心の周りへ同じ角度だけ運ぶ。
    /// </summary>
    /// <param name="delta">今回回った角度（度）</param>
    /// <param name="deltaSeconds">今回の経過秒数</param>
    private void CarryRiders(float delta, float deltaSeconds) {

        if (footProbe is null) {

            return;

        }

        Vector3 pivot = GameObject.Transform.GetPosition();
        foreach (Character rider in riders) {

            if (!rider.IsRuntimeReady || !rider.Enabled || !rider.GameObject.ActiveInHierarchy || !rider.Motor.IsGrounded) {

                continue;

            }
            Vector3 origin = rider.Position + Vector3.UnitY * FootProbeHeight;
            if (footProbe.Cast(origin, -Vector3.UnitY, FootProbeLength, out RaycastHit hit) && hit.CollisionId == platformCollisionId) {

                rider.Motor.CarryAround(pivot, delta, deltaSeconds);

            }

        }

    }

}
