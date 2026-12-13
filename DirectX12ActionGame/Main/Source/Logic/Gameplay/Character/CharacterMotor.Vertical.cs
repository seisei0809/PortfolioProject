using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

internal sealed partial class CharacterMotor {

    /// <summary>
    /// 上向き速度を設定し、上昇中の接地吸着を解除する。
    /// </summary>
    /// <param name="velocity">上向き初速。足場で停止する時は0</param>
    public void Launch(float velocity) {

        if (!float.IsFinite(velocity) || velocity < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(velocity), "指定された値が許容範囲外です。");

        }

        bool fromGround = IsGrounded;
        VerticalVelocity = velocity;
        IsGrounded = false;
        if (fromGround) {

            // 動く足場からの踏み切りでは、足場の速度を慣性として持って飛ぶ。
            _carry.LeaveGround();

        }
        if (velocity > 0) {

            Launched?.Invoke(fromGround);

        }

    }
    /// 重力で落下させ、足元のRaycastで見つけた地面へ着地させる。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    internal void StepVertical(float deltaSeconds) {

        if (_positionHolds.Any) {

            VerticalVelocity = 0;
            return;

        }

        if (_groundProbe is null || deltaSeconds <= 0.0f || SuspendGravity) {

            return;

        }

        // 足場から引き継いだ慣性は空中の間だけ水平に進める。足場そのものはもう追わない。
        bool wasGrounded = IsGrounded;
        if (!wasGrounded && _carry.AirInertia != Vector3.Zero) {

            SetPosition(ResolveMovementPosition(Position, _carry.AirInertia * deltaSeconds));

        }

        // 速度を先に更新し、このFrameで落ちる距離だけ足元の下まで地面を探す。
        float previousVelocity = VerticalVelocity;
        VerticalVelocity -= _gravity * GravityScale * deltaSeconds;
        float verticalStep = (previousVelocity + VerticalVelocity) * 0.5f * deltaSeconds;
        Vector3 position = Position;
        float fall = Math.Max(0.0f, -verticalStep);
        float feet = position.Y - _footOffset;
        float probeLength = _probeStartHeight + fall + (IsGrounded ? _groundSnapDistance : 0.0f);
        float? groundHeight = ProbeFootprint(position, feet, probeLength);
        float nextFeet = feet + verticalStep;
        if (groundHeight is float ground && VerticalVelocity <= 0.0f && nextFeet <= ground + (IsGrounded ? _groundSnapDistance : 0.0f)) {

            // 上る時は体が段へめり込まないようすぐ上面へ合わせ、接地したまま降りる時だけ決まった速さで下げて一段ずつ落ちる見た目を消す。
            float target = ground;
            if (IsGrounded && _stepSpeed > 0.0f && ground < feet - 1.0e-3f) {

                target = Math.Max(ground, feet - _stepSpeed * deltaSeconds);

            }
            else if (IsGrounded && _stepSpeed > 0.0f && ground > feet + 0.02f) {

                // 上った分は見た目だけ下に残し、決まった速さで上面へ追いつかせる。
                Vector3 remaining = _handoffSeconds > 0.0f ? _handoffOffset * (1.0f - _handoffElapsed / _handoffSeconds) : Vector3.Zero;
                Vector3 offset = remaining - Vector3.UnitY * (ground - feet);
                // 見た目の差は上れる段の高さまでに留め、追いつかないまま体が床へ沈まないようにする。
                if (offset.Length() > _stepHeight) {

                    offset = Vector3.Normalize(offset) * _stepHeight;

                }
                HandOffPosition(offset, offset.Length() / _stepSpeed);

            }

            position.Y = target + _footOffset;
            VerticalVelocity = 0.0f;
            IsGrounded = true;

        }
        else {

            position.Y = nextFeet + _footOffset;
            IsGrounded = false;

        }

        SetPosition(position);
        _carry.EndStep(IsGrounded, wasGrounded);

    }
    /// <summary>
    /// 現在位置の真下にある地面の高さを調べる。地面を探す部品が無い、または見つからない場合はnullを返す。
    /// </summary>
    /// <param name="searchDistance">足元から下へ探す最大距離</param>
    /// <returns>地面のWorld高さ</returns>
    internal float? ProbeGroundHeight(float searchDistance) {

        if (_groundProbe is null) {

            return null;

        }

        Vector3 position = Position;
        return ProbeGroundAt(position.X, position.Y - _footOffset, position.Z, _probeStartHeight + searchDistance);

    }
    /// <summary>
    /// 指定した足元の真下にある地面の高さを調べる。地面を探す部品が無い、または見つからない場合はnullを返す。
    /// </summary>
    /// <param name="feet">調べる足元のWorld位置</param>
    /// <param name="searchDistance">足元から下へ探す最大距離</param>
    /// <returns>地面のWorld高さ</returns>
    internal float? ProbeGroundHeightAt(Vector3 feet, float searchDistance) => ProbeGroundAt(feet.X, feet.Y, feet.Z,
        _probeStartHeight + searchDistance);
    /// <summary>
    /// 体の中心と、足先・かかとの位置から地面を探し、立つ高さを返す。
    /// </summary>
    /// <param name="position">論理位置</param>
    /// <param name="feetY">足元のY座標</param>
    /// <param name="searchLength">Rayを伸ばす長さ</param>
    /// <returns>立つ地面のWorld高さ。見つからなければnull</returns>
    private float? ProbeFootprint(Vector3 position, float feetY, float searchLength) {

        float? center = ProbeGroundAt(position.X, feetY, position.Z, searchLength);
        if (_footReach <= 0.0f) {

            return center;

        }

        // 足先とかかとからも真下へ探し、段の上面として上れる高さの中で一番高い所に立つ。
        // かかとが高い段に残っている間はその段に立ち、足先だけが高い段へ届いたら足先の段へ上る。
        Vector3 forward = GameMath.DirectionFromYaw(_yaw);
        float? best = center;
        foreach (float sign in (ReadOnlySpan<float>)[1.0f, -1.0f]) {

            Vector3 at = position + forward * (_footReach * sign);
            if (ProbeGroundAt(at.X, feetY, at.Z, searchLength) is float height && height <= feetY + _stepHeight
                && (best is not float current || height > current)) {

                best = height;

            }

        }

        return best;

    }
    /// <summary>
    /// 足先・かかとで地面を探す距離と、上れる高さ、高さを合わせる速さを設定する。
    /// </summary>
    /// <param name="reach">体の中心から前後へ探す距離（m）</param>
    /// <param name="stepHeight">段の上面として受け入れる高さ（m）</param>
    /// <param name="stepSpeed">高さを合わせる速さ（m/秒）</param>
    internal void SetFootprint(float reach, float stepHeight, float stepSpeed) {

        _footReach = reach;
        _stepHeight = stepHeight;
        _stepSpeed = stepSpeed;

    }
    /// <summary>
    /// 足元の高さを基準に、接地Rayを始める高さから真下へ地面を探す。地面を探す部品が無ければnullを返す。
    /// </summary>
    /// <param name="x">Rayを撃つ位置のX座標</param>
    /// <param name="feetY">足元のY座標</param>
    /// <param name="z">Rayを撃つ位置のZ座標</param>
    /// <param name="searchLength">Rayを伸ばす長さ</param>
    /// <returns>見つかった地面のWorld高さ。見つからなければnull</returns>
    private float? ProbeGroundAt(float x, float feetY, float z,
        float searchLength) => _groundProbe?.Invoke(new Vector3(x, feetY + _probeStartHeight, z), searchLength);

}
