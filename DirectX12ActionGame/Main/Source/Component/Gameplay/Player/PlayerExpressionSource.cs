namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Stateの通知とTimelineの要求を優先度で解決し、顔の補間へ配るObserver。
/// </summary>
internal sealed class PlayerExpressionSource : IExpressionSource {

    /// <summary>
    /// 優先度を解決した要求を通知する。
    /// </summary>
    public event Action<ExpressionRequest>? ExpressionRequested;

    /// <summary>
    /// 表情と状態の対応を保持する。
    /// </summary>
    private readonly FaceSettings _settings;
    /// <summary>
    /// 現在の行動を保持する。
    /// </summary>
    private IState<PlayerStateLifetime>? _state;
    /// <summary>
    /// 行動内のTimeline要求を保持する。
    /// </summary>
    private ExpressionRequest? _timeline;
    /// <summary>
    /// 前Frameの行動参照キーを保持する。
    /// </summary>
    private string _lastKey = string.Empty;
    /// <summary>
    /// 最後に配った表情を保持する。
    /// </summary>
    private string _lastExpression = string.Empty;
    /// <summary>
    /// 演出が行動の表情より優先して指定している表情を保持する。指定がなければnull。
    /// </summary>
    private string? _override;

    /// <summary>
    /// JSONの表情対応を保持する。
    /// </summary>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal PlayerExpressionSource(FaceSettings settings) {

        _settings = settings;

    }

    /// <summary>
    /// Timeline内で表情を切り替える。
    /// </summary>
    /// <param name = "expression">face.expressionsに登録された表情id</param>
    public void RequestTimeline(string expression) {

        _settings.RequireExpression(expression, "Timeline.face");
        _timeline = new ExpressionRequest(this, expression, (_state?.ExpressionPriority ?? 0) + 1);
        Update();

    }
    /// <summary>
    /// 行動の表情やTimelineの要求より優先する表情を指定または解除する。せめぎあいなどの演出が顔を固定するために使う。
    /// </summary>
    /// <param name = "expression">face.expressionsに登録された表情id。解除する時はnull</param>
    public void SetOverride(string? expression) {

        if (expression is not null) {

            _settings.RequireExpression(expression, "override");

        }

        _override = expression;
        Update();

    }

    /// <summary>
    /// State変更の通知を受け、前の行動の要求を捨てる。
    /// </summary>
    /// <param name = "state">現在の行動Stateを取得する関数</param>
    internal void OnStateChanged(IState<PlayerStateLifetime> state) {

        _state = state;
        _timeline = null;
        _lastKey = string.Empty;
        Update();

    }
    /// <summary>
    /// 現在の行動の参照キーと優先度から表情を通知する。
    /// </summary>
    internal void Update() {

        string key = _state?.ExpressionKey ?? _settings.NeutralExpression;
        if (key != _lastKey) {

            _lastKey = key;
            _timeline = null;
            _settings.RequireExpression(_settings.States.GetValueOrDefault(key, key), "face.states." + key);

        }

        string expression = _settings.States.GetValueOrDefault(key, key);
        ExpressionRequest request = new(_state ?? (object)this, expression, _state?.ExpressionPriority ?? 0);
        if (_timeline is not null && _timeline.Priority > request.Priority) {

            request = _timeline;

        }

        if (_override is not null) {

            request = new ExpressionRequest(this, _override, int.MaxValue);

        }

        if (_lastExpression == request.Expression) {

            return;

        }

        _lastExpression = request.Expression;
        ExpressionRequested?.Invoke(request);

    }
    /// <summary>
    /// 要求の寿命を終了する。
    /// </summary>
    internal void Reset() {

        _override = null;
        _state = null;
        _timeline = null;
        _lastKey = string.Empty;
        _lastExpression = string.Empty;
        Update();

    }

}
