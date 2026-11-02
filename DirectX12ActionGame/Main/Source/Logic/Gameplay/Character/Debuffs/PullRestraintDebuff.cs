namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ブラックホールの引き寄せ中に、対象を引き寄せ先へ動かしながら一定時間拘束するデバフ。
/// </summary>
internal sealed class PullRestraintDebuff : PositionHoldDebuff {

    /// <summary>
    /// 拘束が残っている秒数を保持する。
    /// </summary>
    private float _remaining;

    /// <summary>
    /// 付与者・定義・位置を所有するMotorを受け取り、位置拘束を作る。
    /// </summary>
    /// <param name = "source">付与元</param>
    /// <param name = "definition">デバフの定義</param>
    /// <param name = "motor">拘束するCharacterのMotor</param>
    internal PullRestraintDebuff(object source, DebuffDefinition definition, CharacterMotor motor) : base(source,
        definition, motor.HoldPosition()) {

    }
    /// <summary>
    /// 残り時間を、指定した秒数と今の残りの長い方へ延ばす。
    /// </summary>
    /// <param name = "seconds">拘束を保つ秒数</param>
    internal void Refresh(float seconds) => _remaining = MathF.Max(_remaining, seconds);
    /// <summary>
    /// 拘束の位置を指定点へ近づける。
    /// </summary>
    /// <param name = "target">引き寄せ先のWorld位置</param>
    /// <param name = "maximumDistance">このFrameで移動できる最大距離</param>
    /// <param name = "stoppingDistance">引き寄せ先の手前で止める距離</param>
    internal void MoveTowards(System.Numerics.Vector3 target, float maximumDistance,
        float stoppingDistance) => Hold.MoveTowards(target, maximumDistance, stoppingDistance);
    /// <summary>
    /// 残り時間を進め、0になったら解除する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める時間の秒数</param>
    internal override void Tick(float deltaSeconds) {

        _remaining -= deltaSeconds;
        if (_remaining <= 0) {

            Dispose();

        }

    }

}
