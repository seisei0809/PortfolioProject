using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

internal sealed partial class CharacterMotor {

    /// <summary>
    /// 指定方向へ最短の角度差でYawを近づける。180度反転は負のYaw方向へ統一する。
    /// </summary>
    /// <param name="direction">向きたいWorld方向。XZ成分だけを使う</param>
    /// <param name="maximumDegrees">今回回せる最大角度</param>
    public void Face(Vector3 direction, float maximumDegrees) {

        if (direction.X * direction.X + direction.Z * direction.Z <= float.Epsilon) {

            return;

        }

        float targetYaw = GameMath.YawDegreesOf(direction);
        float delta = NormalizeAngle(targetYaw - _yaw);
        // 真後ろでは左右が等距離なので、同じ向きの表現差や丸め誤差で回り方が変わらないようにする。
        if (MathF.Abs(delta) >= 180.0f - HalfTurnEpsilonDegrees) {

            delta = -180.0f;

        }

        _yaw = NormalizeAngle(_yaw + Math.Clamp(delta, -MathF.Max(maximumDegrees, 0.0f), MathF.Max(maximumDegrees, 0.0f)));
        ApplyYaw();

    }
    /// <summary>
    /// 指定方向へYawを即座に合わせる。
    /// </summary>
    /// <param name="direction">向きたいWorld方向。XZ成分だけを使う</param>
    public void FaceImmediately(Vector3 direction) {

        Face(direction, 360.0f);

    }
    /// <summary>
    /// 足場の回転を論理と表示の正面へ同時に加え、アニメーションの表示位置補正も同じだけ回す。
    /// </summary>
    /// <param name="yawDegrees">足場が回った角度（度）</param>
    internal void CarryFacing(float yawDegrees) {

        RequireFinite(yawDegrees, nameof(yawDegrees));
        _yaw = NormalizeAngle(_yaw + yawDegrees);
        _visualYaw = NormalizeAngle(_visualYaw + yawDegrees);
        if (_animationOffset != Vector3.Zero) {

            _animationOffset = Vector3.Transform(_animationOffset,
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, GameMath.DegreesToRadians(yawDegrees)));
            SetPosition(_position);

        }
        WriteYaw();

    }
    /// <summary>
    /// アニメーションが表示上で回した方向を論理の正面へ反映する。TransformはClip自身の回転を使うため変更しない。
    /// Clipを切り替える際はEndAnimatedFacingで、回転済みの論理姿勢をTransformへ引き渡す。
    /// </summary>
    /// <param name="direction">現在のアニメーションが向いているWorld方向</param>
    /// <param name="visualOffset">アニメーションの回転中心を合わせるWorld位置補正</param>
    internal void FollowAnimatedFacing(Vector3 direction, Vector3 visualOffset) {

        if (GameMath.Flat(direction).LengthSquared() > float.Epsilon) {

            _yaw = NormalizeAngle(GameMath.YawDegreesOf(direction));

        }

        _animationOffset = visualOffset;
        _animatedFacing = true;
        SetPosition(_position);

    }
    /// <summary>
    /// アニメーションが回した正面をTransformへ引き渡し、一時的な表示位置補正を解除する。
    /// </summary>
    internal void EndAnimatedFacing() {

        _animationOffset = Vector3.Zero;
        _animatedFacing = false;
        SnapFacing();
        SetPosition(_position);

    }
    /// <summary>
    /// 表示の向きを論理の向きへ即座に合わせる。登場・瞬間移動など、回る途中を見せない切り替えで使う。
    /// </summary>
    internal void SnapFacing() {

        _visualYaw = _yaw;
        _visualYawVelocity = 0.0f;
        WriteYaw();

    }
    /// <summary>
    /// 表示中の向きを論理の正面へ引き継ぎ、直前の旋回の追従を止める。
    /// </summary>
    internal void KeepVisibleFacing() {

        _yaw = _visualYaw;
        _visualYawVelocity = 0.0f;

    }
    /// <summary>
    /// 表示だけの追従（向きの遅れ・切り替え時の位置の差）を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void UpdatePresentation(float deltaSeconds) {

        if (_handoffSeconds > 0.0f) {

            _handoffElapsed += deltaSeconds;
            if (_handoffElapsed >= _handoffSeconds) {

                _handoffSeconds = 0.0f;
                _handoffOffset = Vector3.Zero;

            }

            SetPosition(_position);

        }

        if (FacingSmoothSeconds <= 0.0f || _animatedFacing || deltaSeconds <= 0.0f) {

            return;

        }

        float target = _visualYaw + NormalizeAngle(_yaw - _visualYaw);
        _visualYaw = NormalizeAngle(GameMath.SmoothDamp(_visualYaw, target, ref _visualYawVelocity, FacingSmoothSeconds, deltaSeconds));
        WriteYaw();

    }
    /// <summary>
    /// 角度を-180度以上180度未満へ正規化し、180度と-180度を同じ表現にそろえる。
    /// </summary>
    /// <param name="degrees">角度</param>
    /// <returns>正規化した角度</returns>
    private static float NormalizeAngle(float degrees) {

        float wrapped = degrees % 360.0f;
        if (wrapped >= 180.0f) {

            return wrapped - 360.0f;

        }

        if (wrapped < -180.0f) {

            return wrapped + 360.0f;

        }

        return wrapped;

    }
    /// <summary>
    /// 論理の向きをTransformへ反映する。向きの追従を使う時は、表示の向きをUpdatePresentationが進める。
    /// </summary>
    private void ApplyYaw() {

        if (FacingSmoothSeconds > 0.0f) {

            WriteYaw();
            return;

        }

        SnapFacing();

    }
    /// <summary>
    /// 表示の向きをTransformへ書き込む。
    /// </summary>
    private void WriteYaw() {

        _transform.Rotation[1] = NormalizeAngle(_visualYaw + _modelForwardOffset);

    }

}
