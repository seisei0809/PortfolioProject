namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 具体Controllerへ依存せず必要な情報だけを提供する契約。
/// </summary>
internal interface IDamageReferencingEvent {

    /// <summary>
    /// 直書きのDamageを取得する。
    /// </summary>
    float Damage { get; }
    /// <summary>
    /// ProfileのDamage参照キーを取得する。
    /// </summary>
    string DamageKey { get; }

}

