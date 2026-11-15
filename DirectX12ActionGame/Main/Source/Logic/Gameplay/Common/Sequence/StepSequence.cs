namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 配列で決めた段階を一つずつ進め、次の段階の更新は次のFrameまで待つ。
/// </summary>
/// <typeparam name="TStep">この列へ接続する段階の契約</typeparam>
internal sealed class StepSequence<TStep> where TStep : class, ISequenceStep {

    /// <summary>
    /// 生成時に固定する実行順。呼出側の配列を複製し、実行中の入れ替えを防ぐ。
    /// </summary>
    private readonly TStep[] _steps;
    /// <summary>
    /// 現在の配列位置。配列の長さ以上なら終了または開始前。
    /// </summary>
    private int _index;
    /// <summary>
    /// Enterを呼んだ段階があり、終了通知がまだ必要か。
    /// </summary>
    private bool _active;
    /// <summary>
    /// EnterとExit中の再入を防ぐ。Tick中の明示的な移動は許可する。
    /// </summary>
    private bool _changing;
    /// <summary>
    /// Tickの途中で移動したことを検出し、古い段階を二重に進めないための版番号。
    /// </summary>
    private int _revision;

    /// <summary>
    /// 現在の段階を取得する。開始前と終了後はnull。
    /// </summary>
    internal TStep? Current => _active ? _steps[_index] : null;
    /// <summary>
    /// 全段階を終了したか、中断されているかを取得する。
    /// </summary>
    internal bool Finished => _index >= _steps.Length;

    /// <summary>
    /// 空でない段階の配列から、開始前の実行列を作る。
    /// </summary>
    /// <param name="steps">実行する順に並べた段階</param>
    internal StepSequence(TStep[] steps) {

        ArgumentValidation.NotNull(steps);
        if (steps.Length == 0 || steps.Any(step => step is null)) {

            throw new ArgumentException("段階の配列には、nullでない段階を一つ以上指定してください。", nameof(steps));

        }
        _steps = (TStep[])steps.Clone();
        _index = _steps.Length;

    }
    /// <summary>
    /// 最初または指定した段階から開始する。再使用時は前の段階を先に終える。
    /// </summary>
    /// <param name="first">開始する段階。nullなら配列の先頭</param>
    internal void Begin(TStep? first = null) => MoveTo(first is null ? 0 : IndexOf(first));
    /// <summary>
    /// 条件によるやり直しや途中からの再開を、同じ配列内の段階へ接続する。
    /// </summary>
    /// <param name="next">移動先の段階</param>
    internal void Jump(TStep next) => MoveTo(IndexOf(next));
    /// <summary>
    /// 現在の段階だけを進め、終了したら次を開始する。
    /// </summary>
    /// <param name="deltaSeconds">所有者が選んだ時計の経過秒数</param>
    /// <returns>全段階が終了したか</returns>
    internal bool Tick(float deltaSeconds) {

        if (Current is not { } step) {

            return Finished;

        }
        int revision = _revision;
        bool complete = step.Tick(deltaSeconds);
        if (revision == _revision && complete) {

            MoveTo(_index + 1);

        }
        return Finished;

    }
    /// <summary>
    /// 実行中の段階だけをNativeの評価結果へ同期する。
    /// </summary>
    internal void Sync() => Current?.Sync();
    /// <summary>
    /// 実行中の段階を一度だけ終え、再開を待つ終了状態へ戻す。
    /// </summary>
    internal void Stop() => MoveTo(_steps.Length);

    /// <summary>
    /// 所有している段階の配列位置を返す。別の列の段階は受け付けない。
    /// </summary>
    /// <param name="step">検索する段階</param>
    /// <returns>この配列内の位置</returns>
    private int IndexOf(TStep step) {

        int index = Array.FindIndex(_steps, candidate => ReferenceEquals(candidate, step));
        return index >= 0 ? index : throw new ArgumentException("この実行列に含まれていない段階へは移れません。", nameof(step));

    }
    /// <summary>
    /// ExitとEnterをそれぞれ一度呼び、遷移中の再入を拒否する。
    /// </summary>
    /// <param name="index">次の配列位置。配列の長さなら終了</param>
    private void MoveTo(int index) {

        if (_changing) {

            throw new InvalidOperationException("段階の開始・終了中に、別の段階への移動は要求できません。");

        }
        _changing = true;
        try {

            TStep? previous = Current;
            _active = false;
            ++_revision;
            previous?.Exit();
            _index = index;
            _active = index < _steps.Length;
            Current?.Enter();

        }
        finally {

            _changing = false;

        }

    }

}
