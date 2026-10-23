namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 型付きの登録関数からStateを生成し、常駐する移動Stateを所有する。
/// </summary>
internal sealed class PlayerStateFactory {

    /// <summary>
    /// 検証済みの表示と表情設定を保持する。
    /// </summary>
    private readonly IReadOnlyDictionary<string, PlayerStatePresentation> _presentations;
    /// <summary>
    /// State型ごとの型付き生成関数を保持する。
    /// </summary>
    private readonly Dictionary<Type, Delegate> _factories = [];
    /// <summary>
    /// 構築終了後に登録変更を禁止するフラグを保持する。
    /// </summary>
    private bool _sealed;
    /// <summary>
    /// Seal時に生成した常駐Stateをまとめて保持する。Seal前は無い。
    /// </summary>
    private StateBound? _bound;

    /// <summary>
    /// 起動時に一度生成した地上Stateを取得する。
    /// </summary>
    internal PlayerLocomotionState LocomotionState => (_bound ?? throw new InvalidOperationException("PlayerStateFactory is not sealed.")).LocomotionState;
    /// <summary>
    /// Profileの表示設定を生成用に受け取る。
    /// </summary>
    /// <param name = "presentations">State別の表示と表情</param>
    internal PlayerStateFactory(IReadOnlyDictionary<string, PlayerStatePresentation> presentations) {

        _presentations = presentations;

    }
    /// <summary>
    /// Stateの生成関数を、遷移引数の型と一緒に登録する。
    /// </summary>
    /// <typeparam name = "TState">生成するState型</typeparam>
    /// <typeparam name = "TArguments">開始時の引数型</typeparam>
    /// <param name = "factory">Stateを生成する関数</param>
    internal void Register<TState, TArguments>(Func<TArguments, TState> factory)
        where TState : class, IState<PlayerStateLifetime> {

        if (_sealed) {

            throw new InvalidOperationException("State registrations are sealed.");

        }

        _factories.Add(typeof(TState), factory);

    }
    /// <summary>
    /// 共通部品の登録後に常駐Stateを生成し、登録を確定する。
    /// </summary>
    internal void Seal() {

        if (_sealed) {

            throw new InvalidOperationException("State registrations are sealed.");

        }

        _bound = new StateBound { LocomotionState = Create<PlayerLocomotionState>() };
        _sealed = true;

    }
    /// <summary>
    /// Stateの表示と表情設定を取得する。
    /// </summary>
    /// <typeparam name = "T">設定を読むState型</typeparam>
    /// <returns>検証済み設定</returns>
    internal PlayerStatePresentation Presentation<T>() => _presentations[typeof(T).Name];
    /// <summary>
    /// 引数を持たないStateを生成する。
    /// </summary>
    /// <typeparam name = "TState">生成するState型</typeparam>
    /// <returns>新しいState</returns>
    internal TState Create<TState>()
        where TState : class, IState<PlayerStateLifetime> => Create<TState, NoStateArguments>(default);
    /// <summary>
    /// 型付き遷移引数を対応する生成関数へ渡す。
    /// </summary>
    /// <typeparam name = "TState">生成するState型</typeparam>
    /// <typeparam name = "TArguments">開始時の引数型</typeparam>
    /// <param name = "arguments">開始時に固定する値</param>
    /// <returns>生成したState</returns>
    internal TState Create<TState, TArguments>(TArguments arguments)
        where TState : class, IState<PlayerStateLifetime> {

        if (!_factories.TryGetValue(typeof(TState), out Delegate? entry) || entry is not Func<TArguments, TState> factory) {

            throw new InvalidOperationException($"Missing or incompatible State registration: {typeof(TState).Name}");

        }

        return factory(arguments);

    }

    /// <summary>
    /// Seal時に生成した常駐Stateをまとめる。
    /// </summary>
    private sealed class StateBound {

        /// <summary>
        /// 移動の常駐Stateを取得する。
        /// </summary>
        internal required PlayerLocomotionState LocomotionState { get; init; }

    }

}
