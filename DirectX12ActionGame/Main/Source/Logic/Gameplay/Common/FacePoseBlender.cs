namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実時間でMorph Weightを補間し、自動まばたきを合成するPure C#部品。
/// </summary>
internal sealed class FacePoseBlender {

    /// <summary>
    /// 表情の定義を保持する。
    /// </summary>
    private readonly FaceSettings _settings;
    /// <summary>
    /// 切り替え開始時のWeightを保持する。
    /// </summary>
    private Dictionary<string, float> _from = [];
    /// <summary>
    /// 現在表示中のWeightを保持する。
    /// </summary>
    private Dictionary<string, float> _weights = [];
    /// <summary>
    /// 切替先の表情名を保持する。
    /// </summary>
    private string _expression = string.Empty;
    /// <summary>
    /// 補間の経過秒を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 次のまばたきまでの秒を保持する。
    /// </summary>
    private float _blinkWait;
    /// <summary>
    /// まばたきの進行秒を保持する。負数は待機中。
    /// </summary>
    private float _blinkTime = -1;

    /// <summary>
    /// まばたきの進行率を取得する。
    /// </summary>
    internal float BlinkWeight { get; private set; }
    /// <summary>
    /// 現在の表情名を取得する。
    /// </summary>
    internal string Expression => _expression;
    /// <summary>
    /// 設定を保持しneutralから始める。
    /// </summary>
    /// <param name="settings">読み込み時に検証した行動または描画の設定</param>
    internal FacePoseBlender(FaceSettings settings) {

        _settings = settings;
        Reset();

    }
    /// <summary>
    /// 現在の表情から次の表情へ連続して切り替える。
    /// </summary>
    /// <param name="expression">face.expressionsに登録された表情id</param>
    internal void Request(string expression) {

        _settings.RequireExpression(expression, "face");
        if (_expression == expression) {

            return;

        }

        _from = new(_weights);
        _expression = expression;
        _elapsed = 0;
        if (_settings.ClosedExpressions.Contains(expression)) {

            _blinkTime = -1;
            BlinkWeight = 0;
            _blinkWait = NextBlink();

        }

    }
    /// <summary>
    /// 補間とまばたきを進め、最大8 Slotの合成値を返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>このFrameのWeight</returns>
    internal IReadOnlyDictionary<string, float> Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        float seconds = _expression == _settings.NeutralExpression ? _settings.FadeOutSeconds : _settings.FadeInSeconds;
        float k = Math.Clamp(_elapsed / seconds, 0, 1);
        Dictionary<string, float> target = _settings.Expressions[_expression];
        _weights = _from.Keys.Concat(target.Keys).Distinct().ToDictionary(name => name,
            name => _from.GetValueOrDefault(name) + (target.GetValueOrDefault(name) - _from.GetValueOrDefault(name)) * k);
        if (!_settings.ClosedExpressions.Contains(_expression)) {

            _blinkWait -= deltaSeconds;
            if (_blinkWait <= 0 && _blinkTime < 0) {

                _blinkTime = 0;

            }

            if (_blinkTime >= 0) {

                _blinkTime += deltaSeconds;
                BlinkWeight = MathF.Sin(MathF.PI * Math.Clamp(_blinkTime / _settings.BlinkSeconds, 0, 1));
                if (_blinkTime >= _settings.BlinkSeconds) {

                    _blinkTime = -1;
                    BlinkWeight = 0;
                    _blinkWait = NextBlink();

                }

            }

        }

        Dictionary<string, float> output = _weights.Where(w => w.Value > 0).ToDictionary();
        foreach (string name in _settings.BlinkMorph) {

            if (BlinkWeight > 0) {

                output[name] = MathF.Max(output.GetValueOrDefault(name), BlinkWeight * _settings.BlinkWeights.GetValueOrDefault(name, 1.0f));

            }

        }

        // 1つの表情はSchemaで8 Slot以内を保証する。切り替えの途中に切替元・先・まばたきを合わせて8 Slotを超える時は、小さいWeightから除く。
        return output.OrderByDescending(w => w.Value).Take(8).ToDictionary();

    }
    /// <summary>
    /// neutralへ戻し、まばたきを再開する。
    /// </summary>
    internal void Reset() {

        _expression = _settings.NeutralExpression;
        _from = new(_settings.Expressions[_settings.NeutralExpression]);
        _weights = new(_from);
        _elapsed = _settings.FadeOutSeconds;
        _blinkTime = -1;
        BlinkWeight = 0;
        _blinkWait = NextBlink();

    }

    /// <summary>
    /// JSONの最小・最大間で次のまばたき時刻を決める。
    /// </summary>
    /// <returns>次の間隔</returns>
    private float NextBlink() => _settings.BlinkIntervalSeconds[0] + Random.Shared.NextSingle() * (_settings.BlinkIntervalSeconds[1] - _settings.BlinkIntervalSeconds[0]);

}
