namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Damageを直書きまたはProfileの参照名で持つイベントの契約。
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

