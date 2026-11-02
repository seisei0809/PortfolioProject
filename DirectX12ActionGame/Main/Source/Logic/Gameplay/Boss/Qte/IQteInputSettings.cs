namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// QTEの入力（押し合いのゲージ）が使う設定の契約。ボスごとのQTEの設定がこの項目を実装し、入力方式はこの値だけを読む。
/// </summary>
internal interface IQteInputSettings {

    /// <summary>
    /// 入力方式のtypeを取得する。QteInputRegistryに登録された名前。
    /// </summary>
    string InputType { get; }
    /// <summary>
    /// 開始時のゲージ（0より大きく1より小さい）を取得する。
    /// </summary>
    float StartGauge { get; }
    /// <summary>
    /// 押していない間に毎秒減るゲージ量を取得する。
    /// </summary>
    float DrainPerSecond { get; }
    /// <summary>
    /// 負けるたびに減る量へ掛ける倍率を取得する。
    /// </summary>
    float DrainScalePerFailure { get; }
    /// <summary>
    /// 毎秒減るゲージ量の下限を取得する。
    /// </summary>
    float DrainMinimumPerSecond { get; }
    /// <summary>
    /// 1回押すごとに増えるゲージ量を取得する。
    /// </summary>
    float PressGain { get; }

}
