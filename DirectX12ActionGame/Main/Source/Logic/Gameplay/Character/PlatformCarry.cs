using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 動く足場に運ばれた速度と、足場を離れた後に空中で持つ慣性を保持する。
/// </summary>
internal sealed class PlatformCarry {

    /// <summary>
    /// 直前に足場に運ばれた速度を保持する。
    /// </summary>
    private Vector3 _carryVelocity;
    /// <summary>
    /// 前の縦方向の更新の後に足場に運ばれたかを保持する。
    /// </summary>
    private bool _carriedSinceStep;

    /// <summary>
    /// 空中の間だけ水平に進める慣性を取得する。
    /// </summary>
    internal Vector3 AirInertia { get; private set; }

    /// <summary>
    /// 中心の周りをYawだけ回した時の、水平の移動量を求める。Transformと同じYawの向きで回す。
    /// </summary>
    /// <param name="position">回す位置</param>
    /// <param name="pivot">回転中心</param>
    /// <param name="yawDegrees">回すYaw（degree）</param>
    /// <returns>水平の移動量</returns>
    internal static Vector3 RotationDisplacement(Vector3 position, Vector3 pivot, float yawDegrees) {

        float radians = GameMath.DegreesToRadians(yawDegrees);
        float cosine = MathF.Cos(radians);
        float sine = MathF.Sin(radians);
        Vector3 offset = GameMath.Flat(position - pivot);
        Vector3 rotated = new(offset.X * cosine + offset.Z * sine, 0.0f, -offset.X * sine + offset.Z * cosine);
        return rotated - offset;

    }
    /// <summary>
    /// 足場に運ばれた移動量を記録する。
    /// </summary>
    /// <param name="displacement">運ばれた移動量</param>
    /// <param name="deltaSeconds">経過秒数（正）</param>
    internal void Carried(Vector3 displacement, float deltaSeconds) {

        _carryVelocity = displacement / deltaSeconds;
        _carriedSinceStep = true;

    }
    /// <summary>
    /// 足場から踏み切った時に、運ばれていた速度を慣性として持つ。
    /// </summary>
    internal void LeaveGround() => AirInertia = _carryVelocity;
    /// <summary>
    /// 縦方向の更新の結果を受け、着地で慣性を消し、足場の縁から歩いて落ちた時は運ばれていた速度を慣性として引き継ぐ。
    /// </summary>
    /// <param name="grounded">更新後に接地しているか</param>
    /// <param name="wasGrounded">更新前に接地していたか</param>
    internal void EndStep(bool grounded, bool wasGrounded) {

        if (grounded) {

            AirInertia = Vector3.Zero;
            if (!_carriedSinceStep) {

                _carryVelocity = Vector3.Zero;

            }

        }
        else if (wasGrounded) {

            AirInertia = _carryVelocity;

        }

        _carriedSinceStep = false;

    }
    /// <summary>
    /// 運ばれた速度と慣性を消す。瞬間移動や再戦で使う。
    /// </summary>
    internal void Clear() {

        _carryVelocity = Vector3.Zero;
        _carriedSinceStep = false;
        AirInertia = Vector3.Zero;

    }

}
