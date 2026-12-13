using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の途中で、移動入力の向きへ体だけを回す。ロックオン中は相手を狙い続けるので回さない。
/// 回る速さは移動の時と同じ設定を使い、攻撃ごとの値は持たない。
/// </summary>
internal sealed class PlayerAttackSteering {

    /// <summary>
    /// 体の向きを変える移動契約を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// 移動の向きを読み取る入力契約を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// ロックオンの有無を調べる照準契約を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// 地上で回る速さを持つ移動設定を保持する。
    /// </summary>
    private readonly PlayerMovementSettings _movement;
    /// <summary>
    /// 空中で回る速さを持つジャンプ設定を保持する。
    /// </summary>
    private readonly PlayerJumpSettings _jump;

    /// <summary>
    /// 体の向き・入力・照準と、回る速さの設定を受け取る。
    /// </summary>
    /// <param name="motion">体の向きを変える移動契約</param>
    /// <param name="input">移動の向きを読み取る入力契約</param>
    /// <param name="targeting">ロックオンの有無を調べる照準契約</param>
    /// <param name="movement">地上で回る速さを持つ移動設定</param>
    /// <param name="jump">空中で回る速さを持つジャンプ設定</param>
    internal PlayerAttackSteering(PlayerMotion motion, PlayerInputReader input, PlayerTargeting targeting,
        PlayerMovementSettings movement, PlayerJumpSettings jump) {

        _motion = motion;
        _input = input;
        _targeting = targeting;
        _movement = movement;
        _jump = jump;

    }

    /// <summary>
    /// 入力の向きへ1Frame分だけ体を回す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップと時間倍率を適用した秒数</param>
    /// <returns>入力で向きを操作したか</returns>
    internal bool Turn(float deltaSeconds) {

        Vector3 direction = _input.MoveInput;
        if (_targeting.LockOnTarget is not null || direction.LengthSquared() <= _movement.IdleThreshold * _movement.IdleThreshold) {

            return false;

        }

        float speed = _motion.Motor.IsGrounded ? _movement.RotationSpeed : _jump.AirRotationSpeed;
        _motion.Motor.Face(direction, speed * deltaSeconds);
        return true;

    }

}
