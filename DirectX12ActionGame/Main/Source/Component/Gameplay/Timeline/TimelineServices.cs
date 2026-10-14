namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 組立時にサービスを登録し、イベントには取得だけを公開する。
/// </summary>
internal sealed class TimelineServices {

    /// <summary>
    /// 契約型ごとに登録されたサービスを保持する。
    /// </summary>
    private readonly Dictionary<Type, object> _services = [];

    /// <summary>
    /// 必要な契約型でサービスを取得する。
    /// </summary>
    /// <typeparam name = "T">サービスの契約</typeparam>
    /// <returns>登録されたサービスまたはnull</returns>
    public T? Get<T>()
        where T : class => _services.GetValueOrDefault(typeof(T)) as T;

    /// <summary>
    /// 組立時に契約型へサービスを登録する。
    /// </summary>
    /// <typeparam name = "T">サービスの契約</typeparam>
    /// <param name = "service">登録対象</param>
    internal void Add<T>(T? service)
        where T : class {

        if (service is not null && !_services.TryAdd(typeof(T), service)) {

            throw new InvalidOperationException($"Duplicate timeline service: {typeof(T).Name}");

        }

    }

}
