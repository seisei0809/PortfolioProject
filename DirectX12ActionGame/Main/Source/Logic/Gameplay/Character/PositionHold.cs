using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 位置拘束1つの寿命を持ち、別の拘束を解除せずに自身だけを終了する。
/// </summary>
internal sealed class PositionHold : IDisposable {

    /// <summary>
    /// 拘束するMotorを保持する。
    /// </summary>
    private readonly CharacterMotor _motor;
    /// <summary>
    /// この拘束が属する拘束の一覧を保持する。
    /// </summary>
    private readonly CharacterPositionHolds _holds;

    /// <summary>
    /// 拘束中の論理位置を取得する。固定では捕らえた位置、吸引では連続更新した位置を使う。
    /// </summary>
    internal Vector3 Anchor { get; private set; }
    /// <summary>
    /// 再戦や死亡で失効していないかを取得する。
    /// </summary>
    internal bool IsActive => _holds.Contains(this);

    /// <summary>
    /// 拘束するMotorと一覧と固定位置を保持する。
    /// </summary>
    /// <param name="motor">拘束するMotor</param>
    /// <param name="holds">この拘束が属する一覧</param>
    /// <param name="anchor">固定する位置</param>
    internal PositionHold(CharacterMotor motor, CharacterPositionHolds holds, Vector3 anchor) {

        _motor = motor;
        _holds = holds;
        Anchor = anchor;

    }
    /// <summary>
    /// 自身の拘束だけを解除する。繰り返しても安全に終了する。
    /// </summary>
    public void Dispose() => _holds.Remove(this);
    /// <summary>
    /// 拘束の位置を指定点へ近づける。先頭の拘束だけが動かせ、床を突き抜けない。
    /// </summary>
    /// <param name="target">Motorの論理中心で表す引き寄せ先</param>
    /// <param name="maximumDistance">このFrameで移動できる最大距離</param>
    /// <param name="stoppingDistance">引き寄せ先の手前で止める距離</param>
    internal void MoveTowards(Vector3 target, float maximumDistance, float stoppingDistance) {

        if (!float.IsFinite(target.X) || !float.IsFinite(target.Y) || !float.IsFinite(target.Z)) {

            throw new ArgumentOutOfRangeException(nameof(target), "対象の座標には有限値を指定してください。");

        }

        if (!float.IsFinite(maximumDistance) || maximumDistance < 0) {

            throw new ArgumentOutOfRangeException(nameof(maximumDistance), "最大距離には0以上の有限値を指定してください。");

        }

        if (!float.IsFinite(stoppingDistance) || stoppingDistance < 0) {

            throw new ArgumentOutOfRangeException(nameof(stoppingDistance), "停止距離には0以上の有限値を指定してください。");

        }

        if (!_holds.IsFirst(this)) {

            return;

        }

        // 他の拘束を解除した直後も、古い位置ではなく現在地から距離を制限して動かす。
        Vector3 from = _motor.Position;
        Vector3 offset = target - from;
        float distance = offset.Length();
        if (distance <= stoppingDistance || distance <= float.Epsilon) {

            return;

        }

        Vector3 step = offset / distance * MathF.Min(maximumDistance, distance - stoppingDistance);
        Vector3 next = _motor.ResolveHorizontalPosition(from, step);
        next.Y = from.Y + step.Y;

        // 水平の接触解決は共通の地形Query、下降先の床は足元Rayで確かめる。
        float footOffset = _motor.FootOffset;
        Vector3 feet = new(next.X, MathF.Max(from.Y, next.Y) - footOffset, next.Z);
        float? ground = _motor.ProbeGroundHeightAt(feet, MathF.Abs(step.Y) + _motor.GroundSnapDistance);
        if (ground is float floor) {

            next.Y = MathF.Max(next.Y, floor + footOffset);

        }

        Anchor = next;
        _motor.PlaceHeld(next, ground is float height && next.Y <= height + footOffset);

    }

}
