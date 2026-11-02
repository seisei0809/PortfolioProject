using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 注視点から視点までの遮蔽物を調べ、カメラをその手前へ寄せる。
/// </summary>
[SceneComponent("CameraCollision")]
public sealed class CameraCollision : CameraPositionConstraint {

    /// <summary>
    /// 遮蔽物の手前に残す距離を保持する。
    /// </summary>
    [SerializeField]
    private float collisionOffset = 0.3f;
    /// <summary>
    /// 遮蔽物から離れたときに、元の距離へ戻る速さを保持する。
    /// </summary>
    [SerializeField]
    private float returnSharpness = 6.0f;

    /// <summary>
    /// Raycastと距離補間の履歴を持つ計算部を保持する。
    /// </summary>
    private CameraCollisionSolver? solver;

    /// <summary>
    /// 有効な部品として呼ばれた位置を、遮蔽物の手前へ収める。
    /// </summary>
    /// <param name="origin">注視する基準位置</param>
    /// <param name="position">求める視点</param>
    /// <param name="deltaSeconds">前回からの経過秒数</param>
    /// <param name="smoothReturn">遮蔽物から離れたときに滑らかに戻すか</param>
    /// <returns>遮蔽物を越えない視点</returns>
    public override Vector3 ResolvePosition(Vector3 origin, Vector3 position, float deltaSeconds, bool smoothReturn) {

        if (solver is null || !CanApply) {

            return position;

        }
        if (smoothReturn) {

            return solver.ResolveSmoothed(origin, position, deltaSeconds);

        }
        solver.ResetPull();
        return solver.Resolve(origin, position);

    }
    /// <summary>
    /// Raycastで見つけた遮蔽物までの距離から、手前に残す余白を引いて返す。
    /// </summary>
    /// <param name="origin">調べ始める位置</param>
    /// <param name="direction">調べる向き</param>
    /// <param name="maximum">調べる最大距離</param>
    /// <param name="allowedDistance">余白を含めた許容距離</param>
    /// <returns>遮蔽物が見つかった場合はtrue</returns>
    public override bool TryGetAllowedDistance(Vector3 origin, Vector3 direction, float maximum, out float allowedDistance) {

        allowedDistance = maximum;
        if (solver is null || !CanApply || !solver.TryMeasure(origin, direction, maximum, out float distance)) {

            return false;

        }
        allowedDistance = Math.Max(0, distance - solver.CollisionOffset);
        return true;

    }
    /// <summary>
    /// 無効化やカメラの初期化で、距離の補間を解除する。
    /// </summary>
    public override void ResetState() => solver?.ResetPull();

    /// <summary>
    /// 同じGameObjectのRaycastを参照し、調整値を検証して計算部を作る。
    /// </summary>
    protected override void Prepare() {

        SettingsValidation.Number(collisionOffset, "CameraCollision.collisionOffset");
        SettingsValidation.Number(returnSharpness, "CameraCollision.returnSharpness", 0, float.PositiveInfinity, false);
        Raycast raycast = GameObject.RequireComponent<Raycast>("CameraCollisionと同じGameObjectへRaycastを付けてください。");
        solver = new CameraCollisionSolver(raycast, collisionOffset, returnSharpness);

    }

}
