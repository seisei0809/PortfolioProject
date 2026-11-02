using Seisei3DActionGame.Framework;
namespace Seisei3DActionGame;

/// <summary>
/// 同じGameObjectに必要なComponentを取り出す共通の入口。欠けていればシーンやProfileの不備として例外にする。
/// </summary>
internal static class ComponentRequirement {

    /// <summary>
    /// GameObjectから必須Componentを取得し、無ければInvalidDataExceptionを投げる。
    /// </summary>
    /// <param name = "gameObject">Componentを探すGameObject</param>
    /// <param name = "message">Componentが無い時の説明</param>
    /// <returns>見つかったComponent</returns>
    internal static T RequireComponent<T>(this GameObject? gameObject,
        string message) where T : Component => gameObject?.GetComponent<T>() ?? throw new InvalidDataException(message);

}
