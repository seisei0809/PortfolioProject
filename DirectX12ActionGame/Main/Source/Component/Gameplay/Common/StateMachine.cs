namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 現在の状態を1つだけ保持し、Exit → Enterの順で切り替える。
/// </summary>
/// <typeparam name = "TOwner">状態を所有するCharacterの型</typeparam>
internal sealed class StateMachine<TOwner> {

    /// <summary>
    /// 状態へ渡す所有者を保持する。
    /// </summary>
    private readonly TOwner _owner;
    /// <summary>
    /// 遷移中に別の遷移が要求されたかを保持する。
    /// </summary>
    private bool _changing;

    /// <summary>
    /// ExitとEnterの完了後に状態変更を通知する。
    /// </summary>
    internal event Action<IState<TOwner>>? StateChanged;

    /// <summary>
    /// 現在の状態を読み取り専用で取得する。
    /// </summary>
    internal IState<TOwner>? Current { get; private set; }

    /// <summary>
    /// StateMachineを所有者へ接続する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    internal StateMachine(TOwner owner) {

        _owner = owner;

    }
    /// <summary>
    /// 現在の状態を終了し、次の状態を開始する。
    /// </summary>
    /// <param name = "next">遷移先の行動State</param>
    internal void Change(IState<TOwner> next) {

        ArgumentNullException.ThrowIfNull(next);
        if (_changing) {

            throw new InvalidOperationException("State change was requested while another state change is running.");

        }

        // ExitとEnterの途中で別のChangeが走ると状態が二重に開始されるため、再入を禁止する。
        _changing = true;
        try {

            Current?.Exit(_owner);
            Current = next;
            next.Enter(_owner);
            StateChanged?.Invoke(next);

        }
        finally {

            _changing = false;

        }

    }
    /// <summary>
    /// 現在の状態を1Frame分更新する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(float deltaSeconds) {

        Current?.Tick(_owner, deltaSeconds);

    }
    /// <summary>
    /// 現在の状態を終了し、どの状態にも入っていない状態へ戻す。
    /// </summary>
    internal void Stop() {

        IState<TOwner>? current = Current;
        Current = null;
        current?.Exit(_owner);

    }

}
