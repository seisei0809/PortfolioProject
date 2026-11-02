namespace Seisei3DActionGame.UI;

/// <summary>
/// 本体の割合が減った時に、減る前の量を帯として遅れて追いかける値を計算する。プレイヤーのHPとボスのHPで共用する。
/// </summary>
public sealed class TrailingGauge {

    /// <summary>
    /// 減少が始まってから帯が縮み始めるまでの待ち時間（秒）を保持する。
    /// </summary>
    private readonly float _delaySeconds;
    /// <summary>
    /// 帯が縮む速さ（1秒あたりの割合、0から1）を保持する。
    /// </summary>
    private readonly float _speedPerSecond;
    /// <summary>
    /// 直前のFrameの本体の割合を保持する。減少したかを判定するために使う。
    /// </summary>
    private float _previous;
    /// <summary>
    /// 帯の現在の割合を保持する。
    /// </summary>
    private float _trail;
    /// <summary>
    /// 最後に減少してから待った時間（秒）を保持する。
    /// </summary>
    private float _waited;
    /// <summary>
    /// 一度でも値を受け取ったかを保持する。最初のFrameは帯を本体に合わせるため。
    /// </summary>
    private bool _started;

    /// <summary>
    /// 待ち時間と縮む速さを受け取り、帯の計算を組み立てる。
    /// </summary>
    /// <param name="delaySeconds">減少が始まってから縮み始めるまでの秒数（0以上）</param>
    /// <param name="speedPerSecond">1秒あたりに縮む割合（0より大きい）</param>
    public TrailingGauge(float delaySeconds, float speedPerSecond) {

        if (!float.IsFinite(delaySeconds) || delaySeconds < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(delaySeconds), "遅延ゲージの待ち時間には0以上の有限値を指定してください。");

        }
        if (!float.IsFinite(speedPerSecond) || speedPerSecond <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(speedPerSecond), "遅延ゲージの速度には正の有限値を指定してください。");

        }

        _delaySeconds = delaySeconds;
        _speedPerSecond = speedPerSecond;

    }

    /// <summary>
    /// 現在の帯の割合（0から1）を取得する。
    /// </summary>
    public float Trail => _trail;

    /// <summary>
    /// 本体の割合を受け取り、帯の割合を進める。減った時は待ってから縮み、増えた時はすぐに合わせる。
    /// </summary>
    /// <param name="ratio">本体の割合（0から1）</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Update(float ratio, float deltaSeconds) {

        float target = Math.Clamp(ratio, 0.0f, 1.0f);
        if (!_started) {

            // 初回は帯を本体に合わせ、表示開始時に余計な帯を出さない。
            _started = true;
            _previous = target;
            _trail = target;
            return;

        }

        // 新しく減った瞬間に待ち時間を最初から数え直す。
        if (target < _previous) {

            _waited = 0.0f;

        }
        _previous = target;
        // 増えた時と本体に達した時は、帯を即座に本体へ合わせる。
        if (target >= _trail) {

            _trail = target;
            _waited = 0.0f;
            return;

        }
        // 待ち時間を過ぎてから、本体へ向かって一定の速さで縮める。
        _waited += deltaSeconds;
        if (_waited >= _delaySeconds) {

            _trail = MathF.Max(target, _trail - _speedPerSecond * deltaSeconds);

        }

    }

}
