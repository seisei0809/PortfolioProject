using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 注視点からCameraまでの間にある壁を、Raycastで調べる。壁があればCameraを手前へ寄せる。
/// </summary>
internal sealed class CameraCollisionSolver {

    /// <summary>
    /// 壁判定に使うRaycastを保持する。
    /// </summary>
    private readonly Raycast _raycast;
    /// <summary>
    /// 壁に当たった時に、Cameraを壁から手前へ残す距離を保持する。
    /// </summary>
    private readonly float _collisionOffset;
    /// <summary>
    /// 壁で寄せた距離が伸びて戻る時の速さを保持する。大きいほど速く戻る。
    /// </summary>
    private readonly float _returnSharpness;
    /// <summary>
    /// 現在壁で手前へ寄せている距離（m）を保持する。寄せる時は即座に増え、離れる時はゆっくり減る。
    /// </summary>
    private float _pulledDistance;

    /// <summary>
    /// 壁の手前に残す距離を取得する。
    /// </summary>
    internal float CollisionOffset => _collisionOffset;
    /// <summary>
    /// 壁判定に使うRaycastと、壁の手前に残す距離を受け取る。
    /// </summary>
    /// <param name = "raycast">壁判定に使うRaycast</param>
    /// <param name = "collisionOffset">壁の手前に残す距離</param>
    /// <param name = "returnSharpness">壁から離れた時に寄せた距離を戻す速さ</param>
    internal CameraCollisionSolver(Raycast raycast, float collisionOffset, float returnSharpness) {

        _raycast = raycast;
        _collisionOffset = collisionOffset;
        _returnSharpness = returnSharpness;

    }
    /// <summary>
    /// 注視点からCameraの希望位置までに壁があれば、Hit位置の手前へ寄せる。
    /// </summary>
    /// <param name = "pivot">Cameraの注視基準のWorld座標</param>
    /// <param name = "desired">壁判定前のCameraのWorld座標</param>
    /// <returns>壁判定後のCamera位置</returns>
    internal Vector3 Resolve(Vector3 pivot, Vector3 desired) {

        Vector3 toCamera = desired - pivot;
        float length = toCamera.Length();
        if (length <= float.Epsilon || !_raycast.Cast(pivot, toCamera, length, out RaycastHit hit)) {

            return desired;

        }

        return pivot + toCamera / length * Math.Max(hit.Distance - _collisionOffset, 0.0f);

    }
    /// <summary>
    /// 壁で寄せた距離を0へ戻す。視点の初期化や再戦で使う。
    /// </summary>
    internal void ResetPull() => _pulledDistance = 0.0f;
    /// <summary>
    /// 注視点からCameraの希望位置までの壁で寄せる距離を、平滑化して決める。寄せる時は即座に、離れる時は設定した速さで戻す。
    /// 平滑化した距離は壁で許される距離より手前にしか寄らないため、Cameraは壁の外へ出ない。
    /// </summary>
    /// <param name = "pivot">Cameraの注視基準のWorld座標</param>
    /// <param name = "desired">壁判定前のCameraのWorld座標</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>壁判定と平滑化の後のCamera位置</returns>
    internal Vector3 ResolveSmoothed(Vector3 pivot, Vector3 desired, float deltaSeconds) {

        Vector3 toDesired = desired - pivot;
        float length = toDesired.Length();
        if (length <= float.Epsilon) {

            return desired;

        }

        // 壁が決める手前の距離と、希望位置からの寄せ量。
        float wallDistance = (Resolve(pivot, desired) - pivot).Length();
        float target = MathF.Max(length - wallDistance, 0.0f);
        // 寄せる量が増える時は即座に合わせ、減る時だけ指数関数的に戻す。
        _pulledDistance = target >= _pulledDistance ? target : _pulledDistance + (target - _pulledDistance) * GameMath.ExpBlend(_returnSharpness,
            deltaSeconds);
        float distance = MathF.Max(length - _pulledDistance, 0.0f);
        return pivot + toDesired / length * distance;

    }
    /// <summary>
    /// 指定した向きへ一定距離まで壁があるかを調べ、あれば壁までの距離を返す。
    /// </summary>
    /// <param name = "origin">調べ始めるWorld座標</param>
    /// <param name = "direction">調べる向き</param>
    /// <param name = "reach">調べる最大距離</param>
    /// <param name = "distance">壁までの距離。壁がなければ0</param>
    /// <returns>壁に当たればtrue</returns>
    internal bool TryMeasure(Vector3 origin, Vector3 direction, float reach, out float distance) {

        if (_raycast.Cast(origin, direction, reach, out RaycastHit hit)) {

            distance = hit.Distance;
            return true;

        }

        distance = 0.0f;
        return false;

    }

}
