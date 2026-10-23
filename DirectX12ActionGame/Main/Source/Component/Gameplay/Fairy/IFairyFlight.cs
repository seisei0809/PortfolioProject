namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 発射1回のうち妖精1体分の軌跡。直線の突撃と横薙ぎの違いを、この部品の中に閉じ込める。
/// </summary>
internal interface IFairyFlight {

    /// <summary>
    /// 対象へ到達するまでの秒数を取得する。
    /// </summary>
    float ArriveSeconds { get; }

    /// <summary>
    /// 発射指示を受けた時点の位置と向きを固定する。待ちのある発射は飛び出すまでの間にPlayerが動いても、この時の値を使う。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    void Prepare(IFairyFlightBody body);

    /// <summary>
    /// 飛び出す区間を作って返す。現在位置から飛び始める。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    /// <returns>飛行の区間</returns>
    IFairyFlightPhase Launch(IFairyFlightBody body);

    /// <summary>
    /// 途中で取り消された時に、この軌跡が持つ判定などを解放する。
    /// </summary>
    void Release();

}
