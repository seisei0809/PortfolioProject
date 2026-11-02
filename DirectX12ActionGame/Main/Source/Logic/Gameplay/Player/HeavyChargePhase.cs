namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強攻撃の溜めの段階。
/// </summary>
internal enum HeavyChargePhase {

    /// <summary>
    /// 溜めていない。通常の強攻撃として進む。
    /// </summary>
    Idle,
    /// <summary>
    /// 構えの姿勢まで通常どおり進めている。ここで離せば通常の強攻撃になる。
    /// </summary>
    WindUp,
    /// <summary>
    /// 構えの姿勢で止まって溜めている。
    /// </summary>
    Hold

}

